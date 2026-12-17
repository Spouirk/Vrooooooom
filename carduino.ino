int PIN_BOUTON = 2;
int PIN_LED_VERTE = 5;
int PIN_LED_JAUNE = 6;
int PIN_LED_ROUGE = 7;
int PIN_TRIGGER = 9;
int PIN_ECHO_DIRECTION = 10;
int PIN_ECHO_RECHARGE = 11;

void setup() {
  // put your setup code here, to run once:
  pinMode(PIN_BOUTON, INPUT_PULLUP);

  pinMode(PIN_LED_VERTE, OUTPUT);
  pinMode(PIN_LED_JAUNE, OUTPUT);
  pinMode(PIN_LED_ROUGE, OUTPUT);

  pinMode(PIN_TRIGGER, OUTPUT);
  pinMode(PIN_ECHO_DIRECTION, INPUT);
  pinMode(PIN_ECHO_RECHARGE, INPUT);

  Serial.begin(115200);
}

void loop() {}

void send_mesure_data() {
  unsigned long elapsed_micros = micros();
  digitalWrite(PIN_TRIGGER, HIGH);
  delayMicroseconds(10);
  digitalWrite(PIN_TRIGGER, LOW);

  unsigned long echo = pulseIn(PIN_ECHO_DIRECTION, HIGH, 60000);

  if(echo != 0) {
    float dist = (micros() - elapsed_micros) / 58.0;
    Serial.print("direction ");
    Serial.print(dist);
    Serial.print(" ");
  }

  elapsed_micros = micros();

  digitalWrite(PIN_TRIGGER, HIGH);
  delayMicroseconds(10);
  digitalWrite(PIN_TRIGGER, LOW);

  echo = pulseIn(PIN_ECHO_RECHARGE, HIGH, 60000);

  if(echo != 0) {
    float dist = (micros() - elapsed_micros) / 58.0;
    Serial.print("recharge ");
    Serial.print(dist);
    Serial.print(" ");
  }

  if(digitalRead(PIN_BOUTON) == 0) {
    Serial.print("accelerate 1");
  } else {
    Serial.print("accelerate 0");
  }

  Serial.println();
}

// Handles incoming messages
// Called by Arduino if any serial data has been received
void serialEvent()
{
  String message = Serial.readStringUntil('\n');
  if (message == "LED VERTE") {
    digitalWrite(PIN_LED_VERTE, HIGH);
    digitalWrite(PIN_LED_JAUNE, LOW);
    digitalWrite(PIN_LED_ROUGE, LOW);
  } else if (message == "LED JAUNE") {
    digitalWrite(PIN_LED_JAUNE, HIGH);
    digitalWrite(PIN_LED_VERTE, LOW);
    digitalWrite(PIN_LED_ROUGE, LOW);
  } else if (message == "LED ROUGE") {
    digitalWrite(PIN_LED_ROUGE, HIGH);
    digitalWrite(PIN_LED_VERTE, LOW);
    digitalWrite(PIN_LED_JAUNE, LOW);
  } else if (message == "LED STOP") {
    digitalWrite(PIN_LED_ROUGE, LOW);
    digitalWrite(PIN_LED_VERTE, LOW);
    digitalWrite(PIN_LED_JAUNE, LOW);
  } else if (message == "GET DATA") {
    send_mesure_data();
  }
}