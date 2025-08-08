// utils.h
#ifndef UTILITIES_H
#define UTILITIES_H

#define RST_PIN                 32        
#define SS_PIN_IN               33         

void dump_byte_array(byte *buffer, byte buffer_size);
void format_time_string(byte *buffer, char *output, size_t outputSize);
long calculate_parking_time(byte *in_time, byte *out_time);
int fee_calculating(int parking);
void delay_ms(unsigned long ms);
void wait_and_update(unsigned long timeout);
void handle_entry();
void handle_exit();

#endif