#ifndef RFID_H
#define RFID_H

#include <MFRC522.h>

extern MFRC522::StatusCode status;

MFRC522::StatusCode rfid_authenticate(MFRC522 &rfid, byte block, MFRC522::MIFARE_Key *key, MFRC522::Uid *uid);
MFRC522::StatusCode rfid_read_block(MFRC522 &rfid, byte blockAddr, byte *buffer, byte *size);
MFRC522::StatusCode rfid_write_block(MFRC522 &rfid, byte blockAddr, byte *data, byte dataSize);
void rfid_dump_sector(MFRC522 &rfid, byte sector, MFRC522::MIFARE_Key *key);
void prepare_time_block(byte *data_block, bool is_monthly, bool is_entry);
bool check_card_state(byte *buffer_time, bool is_entry);
void halt_rfid(MFRC522 &rfid);

#endif