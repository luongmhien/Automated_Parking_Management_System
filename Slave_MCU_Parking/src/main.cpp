#include <Arduino.h>
#include <esp_now.h>
#include <WiFi.h>
#include <SPI.h>
#include <ESP32-HUB75-MatrixPanel-I2S-DMA.h>
#include "ESP32-VirtualMatrixPanel-I2S-DMA.h"
#include <NTPClient.h>
#include <esp_wifi.h>
// GPIO Configuration
#define R1_PIN 19
#define G1_PIN 27
#define B1_PIN 21
#define R2_PIN 22
#define G2_PIN 26
#define B2_PIN 23
#define A_PIN 18
#define B_PIN 25
#define C_PIN 15
#define D_PIN 33
#define E_PIN -1
#define LAT_PIN 32
#define OE_PIN 16
#define CLK_PIN 17

// Panel Configuration
#define PANEL_RES_X 64
#define PANEL_RES_Y 32
#define NUM_ROWS 1
#define NUM_COLS 2

int count=0;

// Wi-Fi Configuration
// const char *ssid = "Lau 2";
// const char *password = "tiger@02";

// Time Configuration
char days[7][12] = {"SUN", "MON", "TUE", "WED", "THU", "FRI", "SAT"};
int months[12] = {1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12};
WiFiUDP ntpUDP;
NTPClient timeClient(ntpUDP);

// Display Configuration
MatrixPanel_I2S_DMA *dma_display = nullptr;
VirtualMatrixPanel *display_panel = nullptr;

// Timer
// hw_timer_t *My_timer = NULL;
// volatile bool timerFlag = false;

// Function Prototypes
// void connectWifi();
void setupDisplay();
void setup_now_receiver();
// void setupTimer();
void updateDisplay(int hour, int minute, int second, int date, int monthNum, int year);
// void IRAM_ATTR onTimer();

typedef struct test_struct {
  char command[20];
  uint8_t data_led;
  char text1[30];
  char text2[30];
  char text3[30];
} test_struct;
test_struct receivedData; 

// constexpr char WIFI_SSID[] = "Lau 2";
constexpr char WIFI_SSID[] = "hylm247";
int32_t getWiFiChannel(const char *ssid) {
  if (int32_t n = WiFi.scanNetworks()) {
      for (uint8_t i=0; i<n; i++) {
          if (!strcmp(ssid, WiFi.SSID(i).c_str())) {
              return WiFi.channel(i);
          }
      }
  }
  return 0;
}



void handleLCDCommand(const test_struct& cmd) {
  if (strcmp(cmd.command, "print_time") == 0) {
  // display_panel->clearScreen();
  display_panel->setTextSize(1);
  display_panel->setTextColor(display_panel->color565(255, 0, 0));
  display_panel->setCursor(1, 8);
  display_panel->printf(cmd.text1);
  display_panel->setCursor(1, 16);
  display_panel->printf(cmd.text2);
  display_panel->setTextColor(display_panel->color565(0, 0, 0));
  display_panel->setCursor(1, 8);
  display_panel->printf("              ");
  display_panel->setCursor(1, 16);
  display_panel->printf("             ");
  }
  else if (strcmp(cmd.command, "xoa") == 0){
    display_panel->clearScreen();
  }
  else if (strcmp(cmd.command, "moi_nhap_the") == 0){
      display_panel->clearScreen();
      display_panel->setTextSize(1);
      display_panel->setTextColor(display_panel->color565(0, 255, 0));
      display_panel->setCursor(1, 0);
      display_panel->printf("MOI");
      display_panel->setCursor(21, 0);
      display_panel->printf("NHAP");
      display_panel->setCursor(48, 0);
      display_panel->printf("THE");
      display_panel->setTextColor(display_panel->color565(255, 0, 0));
      display_panel->setCursor(1, 8);
      display_panel->printf(cmd.text1);
      display_panel->setCursor(1, 16);
      display_panel->printf(cmd.text2);
      display_panel->setCursor(1, 24);
      display_panel->printf("SL: %d/50",cmd.data_led);          
  }
  else if (strcmp(cmd.command, "xoa_the") == 0){
      display_panel->clearScreen();
      display_panel->setTextSize(1);
      display_panel->setTextColor(display_panel->color565(0, 255, 0));
      display_panel->setCursor(1, 0);
      display_panel->printf("XOA THE:");
      display_panel->setTextColor(display_panel->color565(255, 0, 0));
      display_panel->setCursor(1, 8);
      display_panel->printf("TOAN BO");
      display_panel->setCursor(1, 16);
      display_panel->printf("BAT KY");
  }
  else if (strcmp(cmd.command, "toan_bo") == 0){
      display_panel->clearScreen();
      display_panel->setTextSize(1);
      display_panel->setTextColor(display_panel->color565(0, 255, 0));
      display_panel->setCursor(1, 0);
      display_panel->printf("DA CHON");
      display_panel->setTextColor(display_panel->color565(255, 0, 0));
      display_panel->setCursor(1, 8);
      display_panel->printf("XOA TOAN BO");
  }
  else if (strcmp(cmd.command, "bat_ky") == 0){
      display_panel->clearScreen();
      display_panel->setTextSize(1);
      display_panel->setTextColor(display_panel->color565(0, 255, 0));
      display_panel->setCursor(1, 0);
      display_panel->printf("DA CHON");
      display_panel->setTextColor(display_panel->color565(255, 0, 0));
      display_panel->setCursor(1, 8);
      display_panel->printf("XOA BAT KY");
  }
  else if (strcmp(cmd.command, "1_lan") == 0){
      display_panel->clearScreen();
      display_panel->setTextSize(1);
      display_panel->setTextColor(display_panel->color565(0, 255, 0));
      display_panel->setCursor(1, 0);
      display_panel->printf("YEU CAU CHI");
      display_panel->setCursor(1, 8);
      display_panel->printf("QUET 1 LAN");
  }
  else if (strcmp(cmd.command, "da_xoa") == 0){
      display_panel->clearScreen();
      display_panel->setTextSize(1);
      display_panel->setTextColor(display_panel->color565(0, 255, 0));
      display_panel->setCursor(1, 0);
      display_panel->printf("THONG BAO");
      display_panel->setTextColor(display_panel->color565(255, 0, 0));
      display_panel->setCursor(1, 8);
      display_panel->printf("THE DA XOA");
  }
  else if (strcmp(cmd.command, "vao") == 0){
      display_panel->clearScreen();
      display_panel->setTextSize(1);
      display_panel->setTextColor(display_panel->color565(0, 255, 0));
      display_panel->setCursor(1, 0);
      if(cmd.data_led == 0)  display_panel->printf("THE THANG");
      else display_panel->printf("THE NGAY");
      display_panel->setTextColor(display_panel->color565(255, 0, 0));
      display_panel->setCursor(1, 8);
      display_panel->printf(cmd.text2);
      display_panel->setCursor(1, 16);
      display_panel->printf("I:");
      display_panel->setCursor(13, 16);
      display_panel->printf(cmd.text1);
      display_panel->setCursor(1, 24);
      display_panel->printf("O:NULL"); 
  }
    else if (strcmp(cmd.command, "dk") == 0){
      display_panel->clearScreen();
      display_panel->setTextSize(1);
      display_panel->setTextColor(display_panel->color565(0, 255, 0));
      display_panel->setCursor(1, 0);
      display_panel->printf("CHON");
      display_panel->setCursor(27, 0);
      display_panel->printf("DANG");
      display_panel->setCursor(53, 0);
      display_panel->printf("KY");
      display_panel->setTextColor(display_panel->color565(255, 0, 0));
      display_panel->setCursor(1, 8);
      display_panel->printf("+ THANG");
      display_panel->setCursor(1, 16);
      display_panel->printf("+ NGAY");
  }
      else if (strcmp(cmd.command, "dk_thang") == 0){
      display_panel->clearScreen();
      display_panel->setTextSize(1);
      display_panel->setTextColor(display_panel->color565(0, 255, 0));
      display_panel->setCursor(1, 0);
      display_panel->printf("DA CHON");
      display_panel->setTextColor(display_panel->color565(255, 0, 0));
      display_panel->setCursor(1, 8);
      display_panel->printf("THE THANG");
  }
      else if (strcmp(cmd.command, "dk_ngay") == 0){
      display_panel->clearScreen();
      display_panel->setTextSize(1);
      display_panel->setTextColor(display_panel->color565(0, 255, 0));
      display_panel->setCursor(1, 0);
      display_panel->printf("DA CHON");
      display_panel->setTextColor(display_panel->color565(255, 0, 0));
      display_panel->setCursor(1, 8);
      display_panel->printf("THE NGAY");
  }
      else if (strcmp(cmd.command, "xoa_bk") == 0){
      display_panel->clearScreen();
      display_panel->setTextSize(1);
      display_panel->setTextColor(display_panel->color565(0, 255, 0));
      display_panel->setCursor(1, 0);
      display_panel->printf("THONG BAO");
      display_panel->setTextColor(display_panel->color565(255, 0, 0));
      display_panel->setCursor(1, 8);
      display_panel->printf("NHAP THE");
      display_panel->setCursor(1, 16);
      display_panel->printf("MUON XOA");
  }
  else if (strcmp(cmd.command, "ra") == 0){
      display_panel->clearScreen();
      display_panel->setTextSize(1);
      display_panel->setTextColor(display_panel->color565(0, 255, 0));
      display_panel->setCursor(1, 0);
      if(cmd.data_led == 0)  display_panel->printf("THE THANG");
      else display_panel->printf("THE NGAY");
      display_panel->setTextColor(display_panel->color565(255, 0, 0));
      display_panel->setCursor(1, 8);
      display_panel->printf(cmd.text3);
      display_panel->setCursor(1, 16);
      display_panel->printf("I:");
      display_panel->setCursor(13, 16);
      display_panel->printf(cmd.text1);
      display_panel->setCursor(1, 24);
      display_panel->printf("O:");
      display_panel->printf(cmd.text2);
  }  
  else if (strcmp(cmd.command, "tra_phi") == 0){
      display_panel->clearScreen();
      display_panel->setTextSize(1);
      display_panel->setTextColor(display_panel->color565(0, 255, 0));
      display_panel->setCursor(1, 0);
      display_panel->printf("%d.000 VND",cmd.data_led);
      display_panel->setTextColor(display_panel->color565(255, 0, 0));
      display_panel->setCursor(1, 8);
      display_panel->printf(cmd.text3);
      display_panel->setCursor(1, 16);
      display_panel->printf("I:");
      display_panel->setCursor(13, 16);
      display_panel->printf(cmd.text1);
      display_panel->setCursor(1, 24);
      display_panel->printf("O:");
      display_panel->printf(cmd.text2);
  }  
}

// Callback khi nhận được dữ liệu
void OnDataRecv(const uint8_t * mac, const uint8_t *incomingData, int len) {
  memcpy(&receivedData, incomingData, sizeof(receivedData));
  Serial.println("Command received");
  handleLCDCommand(receivedData);
}

void setup()   {
    Serial.begin(115200);
      WiFi.mode(WIFI_STA);
      int32_t channel = getWiFiChannel(WIFI_SSID);
    WiFi.printDiag(Serial); // Uncomment to verify channel number before
  esp_wifi_set_promiscuous(true);
  esp_wifi_set_channel(channel, WIFI_SECOND_CHAN_NONE);
  esp_wifi_set_promiscuous(false);
  WiFi.printDiag(Serial); // Uncomment to verify channel change after
    setup_now_receiver();
    // connectWifi();
    // setupTimer();
    setupDisplay();
    timeClient.begin();
    timeClient.setTimeOffset(7*60*60);
    display_panel->clearScreen();

}
 
void loop() {

}

// void connectWifi() {
//     WiFi.begin(ssid, password);
//     while (WiFi.status() != WL_CONNECTED) {
//         delay(500);
//         Serial.print(".");
//     }
//     Serial.println("\nWi-Fi connected.");
// }

void setupDisplay() {
    HUB75_I2S_CFG::i2s_pins _pins = {R1_PIN, G1_PIN, B1_PIN, R2_PIN, G2_PIN, B2_PIN, A_PIN, B_PIN, C_PIN, D_PIN, E_PIN, LAT_PIN, OE_PIN, CLK_PIN};
    HUB75_I2S_CFG mxconfig(PANEL_RES_X, PANEL_RES_Y / 2, NUM_ROWS * NUM_COLS, _pins);

    mxconfig.driver = HUB75_I2S_CFG::SHIFTREG;
    mxconfig.latch_blanking = 1;
    mxconfig.clkphase = false;
    mxconfig.i2sspeed = HUB75_I2S_CFG::HZ_20M;

    dma_display = new MatrixPanel_I2S_DMA(mxconfig);
    display_panel = new VirtualMatrixPanel((*dma_display), NUM_ROWS, NUM_COLS, PANEL_RES_X, PANEL_RES_Y);

    if (!dma_display->begin()) {
        Serial.println("****** !KABOOM! I2S memory allocation failed ***********");
        while (true);
    }

    dma_display->setBrightness8(35);
    display_panel->clearScreen();
    display_panel->setPhysicalPanelScanRate(FOUR_SCAN_32PX_HIGH);
    display_panel->setTextWrap(false);
}

void setup_now_receiver (){
    if (esp_now_init() != ESP_OK){
    Serial.println("Error initializing ESP-NOW");
    return;
  }
  esp_now_register_recv_cb(esp_now_recv_cb_t(OnDataRecv)); 
}
