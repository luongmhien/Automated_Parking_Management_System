// network.c
#include "network.h"
#include "utilities.h" // for delay_ms

typedef struct test_struct {
  char command[20];
  uint8_t data_led;
  char text1[30];
  char text2[30];
  char text3[30];
} test_struct;

test_struct data_to_send;
uint8_t broadcast_address[] = {0xF8, 0xB3, 0xB7, 0x32, 0xFC, 0xE0};
esp_now_peer_info_t peer_info;

void connect_wifi() {
    WiFi.mode(WIFI_AP_STA);
    WiFi.begin(ssid, password);
    while (WiFi.status() != WL_CONNECTED) {
        delay_ms(500);
        Serial.print(".");
    }
    Serial.println("\nWi-Fi connected.");
    Serial.print("Station IP Address: ");
    Serial.println(WiFi.localIP());
    Serial.print("Wi-Fi Channel: ");
    Serial.println(WiFi.channel());
}

void setup_now_transmitter(){
  if (esp_now_init() != ESP_OK) {
    Serial.println("Error initializing ESP-NOW");
    return;
  }

  esp_now_register_send_cb(on_data_sent);

  peer_info.encrypt = false;
  memcpy(peer_info.peer_addr, broadcast_address, 6);
  if (esp_now_add_peer(&peer_info) != ESP_OK){
    Serial.println("Failed to add peer");
    return;
  }
}

void mqtt_callback(char* topic, byte* payload, unsigned int length) {
  Serial.print("Message arrived [");
  Serial.print(topic);
  Serial.print("] ");
  for (unsigned int i = 0; i < length; i++) {
    plate_num[i] = (char)payload[i];
  }
  plate_num[length] = '\0';
  Serial.println(plate_num);
  plate_received = true;
}

void publish_uid(const unsigned long* uid, const char* topic, const char* time) {
  char payload[100];
  char uid_str[33];
  snprintf(uid_str, sizeof(uid_str), "%02X%02X%02X%02X", (unsigned char)uid[0], (unsigned char)uid[1], (unsigned char)uid[2], (unsigned char)uid[3]);
  snprintf(payload, sizeof(payload), "{\"uid\":\"%s\",\"time\":\"%s\"}", uid_str, time);
  client.publish(topic, payload);
}

void get_plate_number(const unsigned long* uid, const char* topic, const char* time_str, unsigned long timeout_ms) {
  publish_uid(uid, topic, time_str);
  plate_received = false;
  unsigned long wait_start = millis();
  while (!plate_received && millis() - wait_start < timeout_ms) {
    client.loop();
    delay_ms(100);
  }
  if (!plate_received) {
    strcpy(plate_num, "UNKNOWN"); // Default if not received
  }
}

void on_data_sent(const uint8_t *mac_addr, esp_now_send_status_t status) {
  char mac_str[18];
  Serial.print("Packet to: ");
  // Copies the sender mac address to a string
  snprintf(mac_str, sizeof(mac_str), "%02x:%02x:%02x:%02x:%02x:%02x",
           mac_addr[0], mac_addr[1], mac_addr[2], mac_addr[3], mac_addr[4], mac_addr[5]);
  Serial.print(mac_str);
  Serial.print(" send status:\t");
  Serial.println(status == ESP_NOW_SEND_SUCCESS ? "Success" : "Fail");
}