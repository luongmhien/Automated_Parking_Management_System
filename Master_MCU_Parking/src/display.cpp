// display.c
#include "display.h"
#include "network.h" // for data_to_send etc.
#include "utilities.h" // for delay_ms

void send_led_command(const char* cmd, uint8_t data_led, const char* text_1, const char* text_2, const char* text_3) {
  strcpy(data_to_send.command, cmd);
  data_to_send.data_led = data_led;
  strncpy(data_to_send.text1, text_1, sizeof(data_to_send.text1));
  strncpy(data_to_send.text2, text_2, sizeof(data_to_send.text1));
  strncpy(data_to_send.text3, text_3, sizeof(data_to_send.text3));
  esp_err_t result = esp_now_send(broadcast_address, (uint8_t*)&data_to_send, sizeof(test_struct));

  if (result == ESP_OK) {
    Serial.println("Success");
  } else {
    Serial.println("Error");
  }
}

void send_entry_display(byte card_type, const char* time_str, const char* plate) {
  send_led_command("vao", card_type, time_str, plate, "");
  delay_ms(3000);
}

void send_exit_display(byte card_type, const char* time_in, const char* time_out, const char* plate, int fee) {
  send_led_command("ra", card_type, time_in, time_out, plate);
  delay_ms(3000);
  if (card_type == 0) { // thẻ ngày
    send_led_command("tra_phi", fee, time_in, time_out, plate);
  }
}

void update_display() {
  int hour = rtc.getHour();
  int minute = rtc.getMinute();
  int second = rtc.getSecond();
  int date = rtc.getDay();
  int month_num = rtc.getMonth();
  int year = rtc.getYear();
  char formatted_time[50];
  char formatted_day[50];
  snprintf(formatted_time, sizeof(formatted_time), "%02d:%02d:%02d", hour, minute, second);
  snprintf(formatted_day, sizeof(formatted_day),"%02d/%02d/%d", date, months[month_num-1], year);
  send_led_command("moi_nhap_the", count_vehicle, formatted_time, formatted_day,"");
}