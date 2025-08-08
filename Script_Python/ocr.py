import socket
import json
import threading
import logging
from paddleocr import PaddleOCR
import sys
import os
import cv2
import numpy as np
import re
if sys.platform == "win32":
    sys.stdout.reconfigure(encoding='utf-8')

# Thiết lập logging
logging.basicConfig(
    level=logging.INFO,
    format='%(asctime)s - %(levelname)s - %(message)s',
    handlers=[
        logging.FileHandler("ocr_server.log"),
        logging.StreamHandler(sys.stdout)
    ]
)

# Khởi tạo PaddleOCR một lần khi server khởi động
ocr = None
try:
    logging.info("Initializing PaddleOCR...")
    ocr = PaddleOCR(
        use_angle_cls=True,
        lang='en',
        det=True,
        rec=True,
        det_db_box_thresh=0.5,
        det_db_unclip_ratio=2.0,
        drop_score=0.7,
        show_log=True
    )
    logging.info("PaddleOCR initialized successfully.")
except Exception as e:
    logging.error(f"Failed to initialize PaddleOCR: {e}")
    sys.exit(1)

def preprocess_image(image_path):
    # Đọc hình ảnh
    img = cv2.imread(image_path)
    if img is None:
        return None
    
    # Lấy kích thước ảnh
    height, width = img.shape[:2]
    
    # Điều chỉnh kích thước dựa trên điều kiện
    if height < 100 and width < 100:
        # Tăng kích thước lên 3 lần với ảnh nhỏ hơn 100x100
        img = cv2.resize(img, None, fx=7.5, fy=7.5, interpolation=cv2.INTER_CUBIC)
    elif height < 500 and width < 500:
        # Tăng kích thước lên 1.5 lần với ảnh lớn hơn 100x100 và nhỏ hơn 500x500
        img = cv2.resize(img, None, fx=1.5, fy=1.5, interpolation=cv2.INTER_CUBIC)
    else:
        # Tăng kích thước lên 0.5 lần với ảnh từ 500x500 trở lên
        img = cv2.resize(img, None, fx=0.5, fy=0.5, interpolation=cv2.INTER_CUBIC)
    
    # Chuyển sang grayscale
    gray = cv2.cvtColor(img, cv2.COLOR_BGR2GRAY)
    
    # Tăng độ tương phản
    clahe = cv2.createCLAHE(clipLimit=2.0, tileGridSize=(8, 8))
    enhanced = clahe.apply(gray)
    
    # Làm mờ để giảm nhiễu
    blurred = cv2.GaussianBlur(enhanced, (5, 5), 0)
    
    # Chuyển lại thành ảnh màu để PaddleOCR xử lý
    processed_img = cv2.cvtColor(blurred, cv2.COLOR_GRAY2BGR)
    
    # Lưu ảnh tạm thời để PaddleOCR đọc
    temp_path = "temp_processed_image.jpg"
    cv2.imwrite(temp_path, processed_img)
    return temp_path

def detect_license_plate(image_path):
    if not os.path.exists(image_path):
        logging.warning(f"Image not found: {image_path}")
        return ""
    
    # Tiền xử lý hình ảnh
    processed_image_path = preprocess_image(image_path)
    if processed_image_path is None:
        logging.warning(f"Failed to preprocess image: {image_path}")
        return ""
    
    try:
        result = ocr.ocr(processed_image_path, cls=True)
    finally:
        if os.path.exists(processed_image_path):
            os.remove(processed_image_path)
    
    license_plate_text = ""
    for line in result:
        if line:
            for word_info in line:
                text = word_info[1][0]
                confidence = word_info[1][1]
                if confidence > 0.7:
                    license_plate_text += text + " "
    
    # Xử lý hậu kỳ để sửa lỗi dấu chấm
    license_plate_text = re.sub(r'(\d+)\s*\.\s*\.\s*(\d+)', r'\1.\2', license_plate_text)
    license_plate_text = re.sub(r'(\d+)\s*\.\s*(\d+)', r'\1.\2', license_plate_text)
    
    # Điều chỉnh ký tự sau dấu "-" (0 thành D, 8 thành B)
    license_plate_text = re.sub(r'(\d+)-0(\d+)', r'\1-D\2', license_plate_text)
    license_plate_text = re.sub(r'(\d+)-8(\d+)', r'\1-B\2', license_plate_text)
    license_plate_text = re.sub(r'(\d+)\s+(\d+)', r'\1-\2', license_plate_text)
    license_plate_text = re.sub(r'(\w+)\s+(\w+)', r'\1-\2', license_plate_text)
    
    logging.info(f"OCR result for {image_path}: {license_plate_text.strip()}")
    return license_plate_text.strip()

def handle_client(client_socket):
    try:
        # Nhận dữ liệu từ client
        data = client_socket.recv(4096).decode('utf-8')
        if not data:
            logging.warning("Received empty data from client.")
            return
        
        # Parse JSON request
        request = json.loads(data)
        image_path = request.get('image_path', '')
        output_text_path = request.get('output_text_path', '')
        logging.info(f"Received request: image_path={image_path}, output_text_path={output_text_path}")
        
        # Thực hiện OCR
        plate_text = detect_license_plate(image_path)
        
        # Ghi kết quả vào file
        with open(output_text_path, 'w', encoding='utf-8') as f:
            f.write(plate_text)
        
        # Gửi phản hồi về client
        response = {'status': 'success', 'plate_text': plate_text}
        client_socket.send(json.dumps(response).encode('utf-8'))
        logging.info(f"Sent response: {response}")
    except Exception as e:
        logging.error(f"Error handling client request: {e}")
        response = {'status': 'error', 'message': str(e)}
        client_socket.send(json.dumps(response).encode('utf-8'))
    finally:
        client_socket.close()

def main():
    # Thiết lập TCP server
    host = '127.0.0.1'
    port = 9999
    
    server_socket = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
    server_socket.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
    server_socket.bind((host, port))
    server_socket.listen(5)
    logging.info(f"OCR server running on {host}:{port}")
    
    try:
        while True:
            client_socket, addr = server_socket.accept()
            logging.info(f"Accepted connection from {addr}")
            # Xử lý client trong thread riêng
            client_thread = threading.Thread(target=handle_client, args=(client_socket,))
            client_thread.start()
    except KeyboardInterrupt:
        logging.info("Shutting down server...")
    finally:
        server_socket.close()

if __name__ == "__main__":
    main()