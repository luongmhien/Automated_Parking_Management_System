import sys
import os
import cv2
import numpy as np
import re
import win32pipe
import win32file
import pywintypes
import time

try:
    from paddleocr import PaddleOCR
except ImportError as e:
    print(f"Failed to import PaddleOCR: {e}")
    print("Please ensure PaddleOCR is installed. Run: pip install paddlepaddle paddleocr")
    sys.exit(1)

try:
    print("Starting PaddleOCR server...")
    ocr = PaddleOCR(
        use_angle_cls=True,
        lang='en',
        det=True,
        rec=True,
        det_db_box_thresh=0.5,
        det_db_unclip_ratio=2.0,
        drop_score=0.7,
        show_log=False
    )
    print("PaddleOCR server started.")
except Exception as e:
    print(f"Failed to initialize PaddleOCR: {e}")
    sys.exit(1)

def preprocess_image(image_path):
    try:
        img = cv2.imread(image_path)
        if img is None:
            print(f"Failed to read image at {image_path}")
            return None
        
        height, width = img.shape[:2]
        
        if height < 100 and width < 100:
            img = cv2.resize(img, None, fx=7.5, fy=7.5, interpolation=cv2.INTER_CUBIC)
        elif height < 500 and width < 500:
            img = cv2.resize(img, None, fx=1.5, fy=1.5, interpolation=cv2.INTER_CUBIC)
        else:
            img = cv2.resize(img, None, fx=0.5, fy=0.5, interpolation=cv2.INTER_CUBIC)
        
        gray = cv2.cvtColor(img, cv2.COLOR_BGR2GRAY)
        clahe = cv2.createCLAHE(clipLimit=2.0, tileGridSize=(8, 8))
        enhanced = clahe.apply(gray)
        blurred = cv2.GaussianBlur(enhanced, (5, 5), 0)
        processed_img = cv2.cvtColor(blurred, cv2.COLOR_GRAY2BGR)
        
        temp_path = "temp_processed_image.jpg"
        cv2.imwrite(temp_path, processed_img)
        return temp_path
    except Exception as e:
        print(f"Error in preprocess_image: {e}")
        return None

def detect_license_plate(image_path):
    try:
        if not os.path.exists(image_path):
            print(f"Image path does not exist: {image_path}")
            return ""
        
        processed_image_path = preprocess_image(image_path)
        if processed_image_path is None:
            return ""
        
        result = ocr.ocr(processed_image_path, cls=True)
        
        license_plate_text = ""
        for line in result:
            if line:
                for word_info in line:
                    text = word_info[1][0]
                    confidence = word_info[1][1]
                    if confidence > 0.7:
                        license_plate_text += text + " "
        
        license_plate_text = re.sub(r'(\d+)\s*\.\s*\.\s*(\d+)', r'\1.\2', license_plate_text)
        license_plate_text = re.sub(r'(\d+)\s*\.\s*(\d+)', r'\1.\2', license_plate_text)
        license_plate_text = re.sub(r'(\d+)-0(\d+)', r'\1-D\2', license_plate_text)
        license_plate_text = re.sub(r'(\d+)-8(\d+)', r'\1-B\2', license_plate_text)
        license_plate_text = re.sub(r'(\d+)\s+(\d+)', r'\1-\2', license_plate_text)
        license_plate_text = re.sub(r'(\w+)\s+(\w+)', r'\1-\2', license_plate_text)
        
        if os.path.exists(processed_image_path):
            os.remove(processed_image_path)
        
        return license_plate_text.strip()
    except Exception as e:
        print(f"Error in detect_license_plate: {e}")
        return ""

def create_pipe_with_retry(pipe_name, max_retries=3, retry_delay=1):
    for attempt in range(max_retries):
        try:
            pipe = win32pipe.CreateNamedPipe(
                pipe_name,
                win32pipe.PIPE_ACCESS_DUPLEX,
                win32pipe.PIPE_TYPE_MESSAGE | win32pipe.PIPE_READMODE_MESSAGE | win32pipe.PIPE_WAIT,
                1,
                65536,
                65536,
                0,
                None
            )
            return pipe
        except pywintypes.error as e:
            if e.winerror == 231:  # All pipe instances are busy
                print(f"Pipe creation failed (attempt {attempt + 1}/{max_retries}): {e}")
                if attempt < max_retries - 1:
                    time.sleep(retry_delay)
                    continue
            raise e
    raise Exception(f"Failed to create named pipe after {max_retries} attempts.")

def main():
    # Tạo named pipe để giao tiếp với C#
    pipe_name = r'\\.\pipe\PaddleOCRServer'
    try:
        pipe = create_pipe_with_retry(pipe_name)
    except Exception as e:
        print(f"Failed to create named pipe: {e}")
        sys.exit(1)

    try:
        while True:
            # Chờ kết nối từ client (C#)
            print("Waiting for client connection...")
            win32pipe.ConnectNamedPipe(pipe, None)
            print("Client connected.")

            # Đọc yêu cầu từ client (đường dẫn tới ảnh)
            try:
                data = win32file.ReadFile(pipe, 65536)
                image_path = data[1].decode('utf-8').strip()
                print(f"Received image path: {image_path}")

                # Nhận diện ký tự
                result = detect_license_plate(image_path)

                # Gửi kết quả về client
                response = result.encode('utf-8')
                win32file.WriteFile(pipe, response)
                print(f"Sent result: {result}")

            except pywintypes.error as e:
                print(f"Pipe error: {e}")
                break
            finally:
                # Ngắt kết nối sau mỗi yêu cầu
                win32pipe.DisconnectNamedPipe(pipe)

    except KeyboardInterrupt:
        print("Server stopped by user.")
    except Exception as e:
        print(f"Unexpected error in main: {e}")
    finally:
        win32file.CloseHandle(pipe)
        print("Named pipe closed.")

if __name__ == "__main__":
    main()