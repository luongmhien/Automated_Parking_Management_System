#include "rfid.h"

MFRC522::StatusCode rfid_authenticate(MFRC522 &rfid, byte block, MFRC522::MIFARE_Key *key, MFRC522::Uid *uid) {
  Serial.println(F("Authenticating using key B..."));
  MFRC522::StatusCode status = rfid.PCD_Authenticate(MFRC522::PICC_CMD_MF_AUTH_KEY_B, block, key, uid);
  if (status != MFRC522::STATUS_OK) {
    Serial.print(F("PCD_Authenticate() failed: "));
    Serial.println(rfid.GetStatusCodeName(status));
  }
  return status;
}

MFRC522::StatusCode rfid_read_block(MFRC522 &rfid, byte blockAddr, byte *buffer, byte *size) {
  MFRC522::StatusCode status = rfid.MIFARE_Read(blockAddr, buffer, size);
  if (status != MFRC522::STATUS_OK) {
    Serial.print(F("MIFARE_Read() failed: "));
    Serial.println(rfid.GetStatusCodeName(status));
  }
  return status;
}

MFRC522::StatusCode rfid_write_block(MFRC522 &rfid, byte blockAddr, byte *data, byte dataSize) {
  MFRC522::StatusCode status = rfid.MIFARE_Write(blockAddr, data, dataSize);
  if (status != MFRC522::STATUS_OK) {
    Serial.print(F("MIFARE_Write() failed: "));
    Serial.println(rfid.GetStatusCodeName(status));
  }
  return status;
}

void rfid_dump_sector(MFRC522 &rfid, byte sector, MFRC522::MIFARE_Key *key) {
  rfid.PICC_DumpMifareClassicSectorToSerial(&(rfid.uid), key, sector);
  Serial.println();
}

void prepare_time_block(byte *data_block, bool is_monthly, bool is_entry) {
  data_block[0] = static_cast<byte>(rtc.getHour());
  data_block[1] = static_cast<byte>(rtc.getMinute());
  data_block[2] = static_cast<byte>(rtc.getSecond());
  data_block[3] = static_cast<byte>(rtc.getDay());
  data_block[4] = static_cast<byte>(rtc.getMonth());
  data_block[5] = static_cast<byte>((rtc.getYear()-2000U));
  data_block[6] = is_monthly ? 1 : 0;
  data_block[7] = is_entry ? 1 : 0;
  data_block[8] = is_entry ? 0 : 1;
  for (byte i = 9; i < 16; i++) {
    data_block[i] = 0x00;
  }
}

bool check_card_state(byte *buffer_time, bool is_entry) {
  if (is_entry) {
    if ((buffer_time[7]==1) && (buffer_time[8]==0)) {
      send_led_command("1_lan", 0, "", "", "");
      delay_ms(3000);
      return true; // Invalid, handled
    }
  } else {
    if ((buffer_time[7] != 1) && (buffer_time[8] != 0)) {
      send_led_command("1_lan", 0, "", "", "");
      delay_ms(3000);
      return true; // Invalid, handled
    }
  }
  return false; // Valid
}

void halt_rfid(MFRC522 &rfid) {
  rfid.PICC_HaltA();
  rfid.PCD_StopCrypto1();
}