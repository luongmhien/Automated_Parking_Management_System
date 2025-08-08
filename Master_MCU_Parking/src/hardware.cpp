#include "hardware.h"
#include "utils.h" // for delay_ms

void activateK(int pin) {
  pinMode(pin, OUTPUT);    // Chuyển chân sang chế độ OUTPUT
  digitalWrite(pin, LOW);  // Kéo chân xuống LOW để kích hoạt
  delay_ms(200);              // Giữ trạng thái kích hoạt trong 200ms (có thể điều chỉnh)
  pinMode(pin, INPUT);     // Chuyển lại chân về chế độ INPUT
}

void activateBuzzer(int pin) {
  digitalWrite(pin, HIGH);
  delay_ms(100);
  digitalWrite(pin, LOW);
  delay_ms(100);
}

void control_barrier(bool open_direction) {
  int pin = open_direction ? REVERSE_PIN : FORWARD_PIN;
  digitalWrite(pin, HIGH);
  delay_ms(1500);
  digitalWrite(pin, LOW);
}

void wait_for_sensor_exit(unsigned long timeout_ms) {
  unsigned long sensor_start = millis();
  while (digitalRead(SENSOR_OUT) == HIGH && millis() - sensor_start < timeout_ms) {
    delay_ms(10); // Giảm tải CPU, kiểm tra cảm biến mỗi 10ms
    Serial.println("khong phat hien cam bien");
  }

  while (digitalRead(SENSOR_OUT) == LOW && millis() - sensor_start < timeout_ms) {
    activateBuzzer(BUZZER);
  }
}

void reset_buzzer() {
  pinMode(BUZZER, INPUT);
  delay_ms(100);
  pinMode(BUZZER, OUTPUT);
}