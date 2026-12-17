// Will be used when adding TryParse with invariant culture
using System.Globalization;
using UnityEngine;

public class SerialHandler : MonoBehaviour
{
	private SafeSerial _serial;

	// Common default serial device on a Windows machine
	[SerializeField] private string serialPort;
	[SerializeField] [Min(0)] private int baudrate;
	private const float OpenAttemptDelay = 5;
	private float _lastOpenAttemptTime = -OpenAttemptDelay;

	// Game specific references
	[SerializeField] private CarController carController;
	private int accelerating;
	private float steerValue;
	private bool message_asked;

	void Start()
	{
		message_asked = false;
		_serial = new SafeSerial(serialPort, baudrate);
		// Guarantee that the newline is common across environments.
		_serial.NewLine = "\n";
		// Once configured, the serial communication must be opened.
		// Just like a file or a socket : the OS handles the hard work.
		OpenSerial();
	}

	// Try to open the configured serial port, rate limited by OpenAttemptDelay
	// Return if we successfully opened.
	private bool OpenSerial()
	{
		// Don't try to re-connect too often
		if (Time.time < _lastOpenAttemptTime + OpenAttemptDelay) return false;
		_lastOpenAttemptTime = Time.time;
		
		// Allow updating the port name in the inspector while running the game.
		_serial.PortName =  serialPort;
		if (!_serial.Open()) {
			return false;
		}

		Debug.Log($"Serial opened on {serialPort}");
		return true;
	}

	void FixedUpdate()
	{
		// If the port is not open and could not be opened, we have nothing to do : return early.
		if (!_serial.IsOpen && !OpenSerial()) return;

		if (!message_asked) {
			// So there is this thing called fucking bullshit where the first line written doesn't get registered so we just send an empty one
			_serial.WriteLine("");
			_serial.WriteLine("GET DATA");
			
			message_asked = true;
		}

		// Prevent blocking if no message is available as we are not doing anything else
		// Alternative solutions : set a timeout, read messages in another thread, coroutines, futures...
		if (_serial.BytesToRead <= 0) return;
		string message = _serial.ReadLine();
		
		Debug.Log(message);

		if (message.Length == 0)
		{
			if(accelerating == 1) {carController.Accelerate();}
			carController.KillOrthogonalVelocity();
			carController.Steer(steerValue, accelerating == 1?true:false);
			return;
		}
		
		// Trim leading and trailing whitespaces makes it easier to handle different line endings.
		// Arduino uses \r\n by default with `.println()`.
		message = message.Trim();
		Debug.Log(message);
		// Split the message on spaces, so we can read the header and possible arguments.
		var messageParts = message.Split(' ');

		int nbArgs = messageParts.Length/2;

		for (int i = 0; i < nbArgs; i++)
		{
			string header = messageParts[2*i];
			string argument = messageParts[2*i + 1];

			switch (header) {
			case "direction":
				float.TryParse(argument, NumberStyles.Float, CultureInfo.InvariantCulture, out float number);
				
				if(number<15) {number = 15;}
				else if (number>30) {number = 30;}

				steerValue = -(number-22.5f)/7.5f;
				
				break;

			case "recharge":
				//Debug.Log("Recharge " + arguments[0]);
				break;
			
			case "accelerate":
				int.TryParse(argument, out accelerating);
				break;
			
			default:
				Debug.Log($"Unknown message: {message}");
				break;
			}
		}

		if(accelerating == 1) {carController.Accelerate();}
		carController.KillOrthogonalVelocity();
		carController.Steer(steerValue, (accelerating == 1?true:false));
		message_asked = false;
	}

	// int state : 0 = green, 1 = yellow, 2 = red, 3 = none
	public void SetLed(int state)
	{
		switch (state)
		{
			case 0:
				_serial.WriteLine("LED VERTE");
				break;
			case 1:
				_serial.WriteLine("LED JAUNE");
				break;
			case 2:
				_serial.WriteLine("LED ROUGE");
				break;
			default:
				_serial.WriteLine("LED STOP");
				break;
		}
	}

	private void OnDestroy()
	{
		_serial.Close();
	}
}
