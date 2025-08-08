from paddleocr import PaddleOCR
import sys
import os
import cv2
import numpy as np
import re
if sys.platform == "win32":
    sys.stdout.reconfigure(encoding='utf-8')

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
        return ""
    
    # Tiền xử lý hình ảnh
    processed_image_path = preprocess_image(image_path)
    if processed_image_path is None:
        return ""
    
    # Khởi tạo PaddleOCR với các tham số tối ưu
    ocr = PaddleOCR(
        use_angle_cls=True,
        lang='en',
        det=True,  # Bật phát hiện vùng
        rec=True,
        det_db_box_thresh=0.5,  # Giảm ngưỡng để phát hiện vùng chính xác hơn
        det_db_unclip_ratio=2.0,  # Tăng tỷ lệ mở rộng vùng
        drop_score=0.7,  # Giảm ngưỡng điểm để giữ lại các ký tự có độ tin cậy thấp hơn
        show_log = False
    )
    
    result = ocr.ocr(processed_image_path, cls=True)
    
    license_plate_text = ""
    for line in result:
        if line:
            for word_info in line:
                text = word_info[1][0]
                confidence = word_info[1][1]
                if confidence > 0.7:  # Giảm ngưỡng confidence để giữ lại nhiều ký tự hơn
                    license_plate_text += text + " "
    
    # Xử lý hậu kỳ để sửa lỗi dấu chấm
    license_plate_text = re.sub(r'(\d+)\s*\.\s*\.\s*(\d+)', r'\1.\2', license_plate_text)
    
    # Gộp "số . số" thành "số.số" (phòng trường hợp chỉ có một khoảng trống giữa các dấu chấm)
    license_plate_text = re.sub(r'(\d+)\s*\.\s*(\d+)', r'\1.\2', license_plate_text)
    
    # Điều chỉnh ký tự sau dấu "-" (0 thành D, 8 thành B)
    license_plate_text = re.sub(r'(\d+)-0(\d+)', r'\1-D\2', license_plate_text)
    license_plate_text = re.sub(r'(\d+)-8(\d+)', r'\1-B\2', license_plate_text)
    license_plate_text = re.sub(r'(\d+)\s+(\d+)', r'\1-\2', license_plate_text)
    license_plate_text = re.sub(r'(\w+)\s+(\w+)', r'\1-\2', license_plate_text)
    # Xóa file tạm
    # os.remove(processed_image_path)
    
    return license_plate_text.strip()

def write_text_on_image(image_path, text, output_path):
    # Đọc ảnh gốc
    img = cv2.imread(image_path)
    if img is None:
        return
    
    # Thiết lập font và các thông số
    font = cv2.FONT_HERSHEY_SIMPLEX
    font_scale = 1
    color = (0, 255, 0)  # Màu xanh lá
    thickness = 2
    position = (10, 50)  # Vị trí ghi text (góc trên bên trái)
    
    # Ghi text lên ảnh
    cv2.putText(img, text, position, font, font_scale, color, thickness)
    
    # Lưu ảnh kết quả
    cv2.imwrite(output_path, img)

def main():
    input_folder = r"D:\test_folder"
    output_folder = r"D:\test_folder\output"
    image_extensions = ['.jpg', '.jpeg', '.png']
    for filename in os.listdir(input_folder):
        if any(filename.lower().endswith(ext) for ext in image_extensions):
            image_path = os.path.join(input_folder, filename)
            
            # Nhận diện biển số
            plate_text = detect_license_plate(image_path)
            
            # Tạo đường dẫn cho ảnh đầu ra
            output_path = os.path.join(output_folder, f"result_{filename}")
            
            # Ghi kết quả lên ảnh gốc và lưu
            write_text_on_image(image_path, plate_text, output_path)
            
            # In kết quả
            print(f"Image: {filename} - License Plate: {plate_text}")

if __name__ == "__main__":
    main()


# from paddleocr import PaddleOCR
# import sys
# import os
# import cv2
# import numpy as np
# import re
# if sys.platform == "win32":
#     sys.stdout.reconfigure(encoding='utf-8')

# def preprocess_image(image_path):
#     # Đọc hình ảnh
#     img = cv2.imread(image_path)
#     if img is None:
#         return None
#     rsize = cv2.resize(img, None, fx=1.5, fy=1.5, interpolation=cv2.INTER_CUBIC)
#     # Chuyển sang grayscale
#     gray = cv2.cvtColor(rsize, cv2.COLOR_BGR2GRAY)
    
#     # Tăng độ tương phản
#     clahe = cv2.createCLAHE(clipLimit=2.0, tileGridSize=(8, 8))
#     enhanced = clahe.apply(gray)
    
#     # Làm mờ để giảm nhiễu
#     blurred = cv2.GaussianBlur(enhanced, (5, 5), 0)
    
#     # Chuyển lại thành ảnh màu để PaddleOCR xử lý
#     processed_img = cv2.cvtColor(blurred, cv2.COLOR_GRAY2BGR)
    
#     # Lưu ảnh tạm thời để PaddleOCR đọc
#     temp_path = "temp_processed_image.jpg"
#     cv2.imwrite(temp_path, processed_img)
#     return temp_path

# def detect_license_plate(image_path):
#     if not os.path.exists(image_path):
#         return ""
    
#     # Tiền xử lý hình ảnh
#     processed_image_path = preprocess_image(image_path)
#     if processed_image_path is None:
#         return ""
    
#     # Khởi tạo PaddleOCR với các tham số tối ưu
#     ocr = PaddleOCR(
#         use_angle_cls=True,
#         lang='en',
#         det=True,  # Bật phát hiện vùng
#         rec=True,
#         det_db_box_thresh=0.5,  # Giảm ngưỡng để phát hiện vùng chính xác hơn
#         det_db_unclip_ratio=2.0,  # Tăng tỷ lệ mở rộng vùng
#         drop_score=0.7,  # Giảm ngưỡng điểm để giữ lại các ký tự có độ tin cậy thấp hơn
#         # show_log = False
#     )
    
#     result = ocr.ocr(processed_image_path, cls=True)
    
#     license_plate_text = ""
#     for line in result:
#         if line:
#             for word_info in line:
#                 text = word_info[1][0]
#                 confidence = word_info[1][1]
#                 if confidence > 0.7:  # Giảm ngưỡng confidence để giữ lại nhiều ký tự hơn
#                     license_plate_text += text + " "
    
#     # Xử lý hậu kỳ để sửa lỗi dấu chấm
#     license_plate_text = re.sub(r'(\d+)\s*\.\s*\.\s*(\d+)', r'\1.\2', license_plate_text)
    
#     # Gộp "số . số" thành "số.số" (phòng trường hợp chỉ có một khoảng trống giữa các dấu chấm)
#     license_plate_text = re.sub(r'(\d+)\s*\.\s*(\d+)', r'\1.\2', license_plate_text)
#     license_plate_text = re.sub(r'(\w+)\s+(\w+)', r'\1-\2', license_plate_text)
#     # Xóa file tạm
#     # os.remove(processed_image_path)
    
#     return license_plate_text

# def main():
#     image_path = r"D:\python_prj_1\plate_exit_20250415_192122.jpg"
#     plate_text = detect_license_plate(image_path)
#     print(plate_text)

# if __name__ == "__main__":
#     main()

