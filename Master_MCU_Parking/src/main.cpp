#include <Arduino.h>
#include <SPI.h>
#include <MFRC522.h>
#include <esp_now.h>
#include <WiFi.h>
#include <NTPClient.h>
#include <ESP32Time.h>
#include <PubSubClient.h>
#include <time.h>
#include "rfid.h"
#include "hardware.h"
#include "network.h"
#include "display.h"
#include "utilities.h"

// Wi-Fi Configuration
const char *ssid = "hylm247";
const char *password = "hien2002";
int months[12] = {1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12};
WiFiUDP ntp_udp;
NTPClient time_client(ntp_udp, "pool.ntp.org");
ESP32Time rtc; // Quản lý RTC nội bộ   
MFRC522 rfid_in(SS_PIN_IN, RST_PIN); 
MFRC522 rfid_out(SS_PIN_OUT, RST_PIN);  
MFRC522::MIFARE_Key key;

// MQTT Configuration
const char* mqtt_server = "broker.hivemq.com";
const int mqtt_port = 1883;
WiFiClient espClient;
PubSubClient client(espClient);
char plate_num[50] = "";
bool plate_received = false;

unsigned long UID_in[4];
unsigned long UID_out[4];
int count_vehicle = 0;

int parking_time; int save_parking_fee = 0;

void setup() {
    Serial.begin(115200);
    connect_wifi();
    setup_now_transmitter();
    time_client.begin();
    time_client.setTimeOffset(7*60*60);
    bool time_updated = false;
    while (!time_updated) {
        if (time_client.update()) {
            rtc.setTime(time_client.getEpochTime()); // Đặt thời gian thực vào RTC
            Serial.println("Time updated successfully!");
            time_updated = true;
        } else {
            Serial.println("Update time. Retrying...");
            delay_ms(1000); // Đợi 1 giây và thử lại
        }
    }
    Serial.println(WiFi.channel());

    client.setServer(mqtt_server, mqtt_port);
    client.setCallback(mqtt_callback);

    while (!client.connected()) {
      Serial.println("Connecting to MQTT...");
      if (client.connect("ESP32ParkingClient")) {
        Serial.println("Connected to MQTT");
        client.subscribe("parking/plate_number");
      } else {
        Serial.print("Failed, rc=");
        Serial.print(client.state());
        Serial.println(" try again in 5 seconds");
        delay_ms(5000);
      }
    }
    SPI.begin(); 
    rfid_in.PCD_Init(); // Init MFRC522 card
    rfid_out.PCD_Init();

    pinMode(SENSOR_IN,INPUT);
    pinMode(SENSOR_OUT,INPUT);
    pinMode(BUZZER,OUTPUT);
    pinMode(FORWARD_PIN, OUTPUT);
    pinMode(REVERSE_PIN, OUTPUT);
    pinMode(K1_SPEAKER_PIN, INPUT);
    pinMode(K2_SPEAKER_PIN, INPUT);
    pinMode(K3_SPEAKER_PIN, INPUT);
    pinMode(K4_SPEAKER_PIN, INPUT);

  //rtc.adjust(DateTime(F(__DATE__), F(__TIME__)));
  //rtc.adjust(DateTime(2024, 5, 30, 13, 07, 0));

  // tạo key 
  for (byte i = 0; i < 6; i++) {
        key.keyByte[i] = 0xFF;
    }
    Serial.println(F("Scan a MIFARE Classic PICC to demonstrate read and write."));
    Serial.print(F("Using key (for A and B):"));
    dump_byte_array(key.keyByte, MFRC522::MF_KEY_SIZE);
    Serial.println();

unsigned long start_time = millis();
while (millis() - start_time < 3000) { //
  if (rfid_in.PICC_IsNewCardPresent() || rfid_out.PICC_IsNewCardPresent()) {
    break;
  }
  update_display();
  delay_ms(1000);
  client.loop();
  } 
}

void loop(){
  client.loop();
  if (rfid_in.PICC_IsNewCardPresent() && rfid_in.PICC_ReadCardSerial()) {
    handle_entry();
    wait_and_update(3000);
  }
  if (rfid_out.PICC_IsNewCardPresent() && rfid_out.PICC_ReadCardSerial()) {
    handle_exit();
    wait_and_update(3000);
  }
}