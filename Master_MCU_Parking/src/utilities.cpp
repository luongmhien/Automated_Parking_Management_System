// utils.c
#include "utilities.h"
#include "rfid.h"
#include "hardware.h"
#include "network.h"
#include "display.h"

void dump_byte_array(byte *buffer, byte buffer_size) {
    for (byte i = 0; i < buffer_size; i++) {
        Serial.print(buffer[i] < 0x10 ? " 0" : " ");
        Serial.print(buffer[i], HEX);
    }
}

void format_time_string(byte *buffer, char *output, size_t outputSize) {
  snprintf(output, outputSize, "%02d:%02d:%02d", buffer[0], buffer[1], buffer[2]);
}

long calculate_parking_time(byte *in_time, byte *out_time) {
  struct tm time_in = {0};
  time_in.tm_sec = in_time[2];
  time_in.tm_min = in_time[1];
  time_in.tm_hour = in_time[0];
  time_in.tm_mday = in_time[3];
  time_in.tm_mon = in_time[4] - 1; // tm.tm_mon is 0-11
  time_in.tm_year = in_time[5] + 100; // Year since 1900, in_time[5] = year - 2000 -> +100 for 2000s

  struct tm time_out = {0};
  time_out.tm_sec = out_time[2];
  time_out.tm_min = out_time[1];
  time_out.tm_hour = out_time[0];
  time_out.tm_mday = out_time[3];
  time_out.tm_mon = out_time[4] - 1;
  time_out.tm_year = out_time[5] + 100;

  time_t epoch_in = mktime(&time_in);
  time_t epoch_out = mktime(&time_out);

  long diff_seconds = difftime(epoch_out, epoch_in);
  return diff_seconds / 60; // Minutes
}

int fee_calculating(int parking) {
    int phi_gui = 0;
    
    // Kiểm tra nếu parking < 2
    if (parking < 2) {
        phi_gui = 2; // Gán phí gửi tối thiểu là 2
        return phi_gui; // Trả về kết quả luôn, không cần thực hiện vòng lặp
    }
    
    // Tính phí gửi khi parking >= 2
    while (parking >= 2) {
        phi_gui += 2;
        parking -= 2;
    }
    
    return phi_gui;
}

unsigned long previousMillis = 0;
void delay_ms(unsigned long ms) {
  previousMillis = millis();
  while (millis() - previousMillis < ms) {
    client.loop(); // Handle MQTT non-blocking
    // Add other non-blocking tasks if needed
  }
}

void wait_and_update(unsigned long timeout) {
  unsigned long start_time = millis();
  while (millis() - start_time < timeout) { // Timeout to avoid infinite loop
    if (rfid_in.PICC_IsNewCardPresent() || rfid_out.PICC_IsNewCardPresent()) {
      break;
    }
    update_display();
    delay_ms(1000);
    client.loop();
  }
}

void handle_entry() {
  byte sector = 1;
  byte blockAddr = 4;
  byte data_block[16];
  byte buffer_time[18];
  byte buffer_plate[18];
  byte size_time = sizeof(buffer_time);
  byte size_plate = sizeof(buffer_plate);

  if (rfid_authenticate(rfid_in, blockAddr, &key, &(rfid_in.uid)) != MFRC522::STATUS_OK) {
    return;
  }
  if (rfid_read_block(rfid_in, blockAddr, buffer_time, &size_time) != MFRC522::STATUS_OK) {
    return;
  }
  Serial.println("~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~");
  Serial.print(F("Data in block ")); Serial.print(blockAddr); Serial.println(F(":"));
  dump_byte_array(buffer_time, 6); Serial.println();
  rfid_dump_sector(rfid_in, sector, &key);

  if (check_card_state(buffer_time, true)) {
    halt_rfid(rfid_in);
    return;
  }

  prepare_time_block(data_block, buffer_time[6] == 1, true);

  if (rfid_write_block(rfid_in, blockAddr, data_block, 16) != MFRC522::STATUS_OK) {
    return;
  }
  if (rfid_read_block(rfid_in, blockAddr, buffer_time, &size_time) != MFRC522::STATUS_OK) {
    return;
  }

  if (rfid_authenticate(rfid_in, 8, &key, &(rfid_in.uid)) != MFRC522::STATUS_OK) {
    return;
  }
  if (rfid_read_block(rfid_in, 8, buffer_plate, &size_plate) != MFRC522::STATUS_OK) {
    return;
  }
  dump_byte_array(buffer_time, 6); Serial.println();
  rfid_dump_sector(rfid_in, sector, &key);

  for (byte i = 0; i < 4; i++) {
    UID_in[i] = rfid_in.uid.uidByte[i];
  }

  char time_in[50];
  format_time_string(buffer_time, time_in, sizeof(time_in));
  get_plate_number(UID_in, "parking/uid_in", time_in);

  send_entry_display(buffer_time[6], time_in, plate_num);
  count_vehicle += 1;

  activateK(K1_SPEAKER_PIN);
  control_barrier(true);  // Open
  control_barrier(false); // Close
  reset_buzzer();

  halt_rfid(rfid_in);
}

void handle_exit() {
  byte sector = 1;
  byte blockAddr = 4;
  byte data_block[16];
  byte buffer_time_in[18];
  byte buffer_time_out[18];
  byte buffer_plate_num[18];
  byte size = sizeof(buffer_time_in);

  if (rfid_authenticate(rfid_out, blockAddr, &key, &(rfid_out.uid)) != MFRC522::STATUS_OK) {
    return;
  }
  if (rfid_read_block(rfid_out, blockAddr, buffer_time_in, &size) != MFRC522::STATUS_OK) {
    return;
  }

  if (rfid_authenticate(rfid_out, 8, &key, &(rfid_out.uid)) != MFRC522::STATUS_OK) {
    return;
  }
  if (rfid_read_block(rfid_out, 8, buffer_plate_num, &size) != MFRC522::STATUS_OK) {
    return;
  }
  rfid_dump_sector(rfid_out, sector, &key);

  if (check_card_state(buffer_time_in, false)) {
    halt_rfid(rfid_out);
    return;
  }

  prepare_time_block(data_block, buffer_time_in[6] == 1, false);

  if (rfid_write_block(rfid_out, blockAddr, data_block, 16) != MFRC522::STATUS_OK) {
    return;
  }
  if (rfid_read_block(rfid_out, blockAddr, buffer_time_out, &size) != MFRC522::STATUS_OK) {
    return;
  }
  rfid_dump_sector(rfid_out, sector, &key);

  for (byte i = 0; i < 4; i++) {
    UID_out[i] = rfid_out.uid.uidByte[i];
  }

  char time_out[50];
  format_time_string(buffer_time_out, time_out, sizeof(time_out));
  get_plate_number(UID_out, "parking/uid_out", time_out);

  if (buffer_time_in[6] == 0) {
    parking_time = calculate_parking_time(buffer_time_in, buffer_time_out);
    save_parking_fee = fee_calculating(parking_time);
  }

  char time_when_in[30];
  format_time_string(buffer_time_in, time_when_in, sizeof(time_when_in));
  send_exit_display(buffer_time_in[6], time_when_in, time_out, plate_num, save_parking_fee);
  count_vehicle -= 1;

  activateK(K2_SPEAKER_PIN);
  control_barrier(true);  // Open
  wait_for_sensor_exit();
  control_barrier(false); // Close
  reset_buzzer();

  halt_rfid(rfid_out);
}