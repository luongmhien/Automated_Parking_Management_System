import sys
import win32pipe
import win32file
import pywintypes

def request_ocr(image_path):
    try:
        # Kết nối tới named pipe
        pipe = win32file.CreateFile(
            r'\\.\pipe\PaddleOCRServer',
            win32file.GENERIC_READ | win32file.GENERIC_WRITE,
            0,
            None,
            win32file.OPEN_EXISTING,
            0,
            None
        )

        # Gửi đường dẫn ảnh tới server
        win32file.WriteFile(pipe, image_path.encode('utf-8'))

        # Nhận kết quả từ server
        data = win32file.ReadFile(pipe, 65536)
        result = data[1].decode('utf-8').strip()

        return result

    except pywintypes.error as e:
        print(f"Error communicating with PaddleOCR server: {e}")
        return "OCR Error"
    finally:
        win32file.CloseHandle(pipe)

def main():
    if len(sys.argv) != 2:
        print("Usage: python paddle_ocr_client.py <image_path>")
        sys.exit(1)

    image_path = sys.argv[1]
    result = request_ocr(image_path)
    print(result)

if __name__ == "__main__":
    main()