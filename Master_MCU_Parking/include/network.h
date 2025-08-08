#ifndef NETWORK_H
#define NETWORK_H

void connect_wifi();
void setup_now_transmitter();
void mqtt_callback(char* topic, byte* payload, unsigned int length);
void publish_uid(const unsigned long* uid, const char* topic, const char* time);
void get_plate_number(const unsigned long* uid, const char* topic, const char* time_str, unsigned long timeout_ms = 5000);

extern typedef struct test_struct {
  char command[20];
  uint8_t data_led;
  char text1[30];
  char text2[30];
  char text3[30];
} test_struct;

extern test_struct data_to_send;
extern uint8_t broadcast_address[];
extern esp_now_peer_info_t peer_info;

void on_data_sent(const uint8_t *mac_addr, esp_now_send_status_t status);

#endif