#ifndef DISPLAY_H
#define DISPLAY_H

void send_led_command(const char* cmd, uint8_t data_led, const char* text_1, const char* text_2, const char* text_3);
void send_entry_display(byte card_type, const char* time_str, const char* plate);
void send_exit_display(byte card_type, const char* time_in, const char* time_out, const char* plate, int fee = 0);
void update_display();

#endif