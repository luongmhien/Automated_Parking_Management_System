#ifndef HARDWARE_H
#define HARDWARE_H

#define SENSOR_IN               4         // cam bien vao
#define SENSOR_OUT              22         // cam bien ra
#define BUZZER                  27         // thay the barrier
#define FORWARD_PIN             25          // motor quay theo chieu kim dong ho
#define REVERSE_PIN             26          // motor quay nguoc chieu kim dong ho
#define K1_SPEAKER_PIN          21
#define K2_SPEAKER_PIN          17
#define K3_SPEAKER_PIN          16
#define K4_SPEAKER_PIN          15

void activateK(int pin);
void activateBuzzer(int pin);
void control_barrier(bool open_direction);
void wait_for_sensor_exit(unsigned long timeout_ms = 10000);
void reset_buzzer();

#endif