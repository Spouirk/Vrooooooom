using System;
using TMPro;
using Unity.Mathematics;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class CarController : MonoBehaviour
{
    [SerializeField] private float accelerationFactor;
    [SerializeField] private float turnFactor;
    [SerializeField] private float driftFactor;
    [SerializeField] private int minSpeedToTurnFactor;
    [SerializeField] private float dragFactor;
    [SerializeField] private float maxSpeed;
    [SerializeField] private float maxEnergy;
    [SerializeField] private float energyDepletionPerSecond;
    [SerializeField] private float energyGainPerRotation;
    [SerializeField] private Rigidbody2D rigidbody;
    [SerializeField] private Slider energySlider;
    [SerializeField] private Image energySliderColor;
    [SerializeField] private TMP_Text energyText;
    [SerializeField] private float maxAngularVelocity;
    [SerializeField] private float slowdownOnReload;
    [SerializeField] private AudioSource engineAudioSource;
    [SerializeField] private float engineVolume;
    [SerializeField] private float enginePitch;
    [SerializeField] private AudioSource screechAudioSource;
    [SerializeField] private float screechVolume;
    [SerializeField] private float screechPitch;
    [SerializeField] private AudioSource refuelAudioSource;
    [SerializeField] private SerialHandler carduino;
    private float currentEnergy;
    private float rotationAngle = 0;
    private int isInGrass;

    void Start()
    {
        currentEnergy = maxEnergy;
        energySlider.maxValue = maxEnergy;
    }

    public void Accelerate()
    {
        if (currentEnergy > 0f)
        {
            rigidbody.AddForce(accelerationFactor * transform.up * (2-isInGrass)/2f, ForceMode2D.Force);
        }
    }

    public void Steer(float input, bool accelerating)
    {
        float minSpeedToTurn = rigidbody.linearVelocity.magnitude / minSpeedToTurnFactor;
        minSpeedToTurn = Mathf.Clamp01(minSpeedToTurn);

        rotationAngle += input * turnFactor * minSpeedToTurn;
        rigidbody.MoveRotation(rotationAngle);
        
        // Limit max speed correlated to energy bar

        float variableMaxSpeed = Mathf.Lerp(maxSpeed - 100*(1-isInGrass), 0, (1 - (currentEnergy/maxEnergy)));
        if (rigidbody.linearVelocity.magnitude > variableMaxSpeed)
        {
            rigidbody.linearVelocity = rigidbody.linearVelocity.normalized * variableMaxSpeed;
        }

        // Friction

        if(!accelerating)
        {
            rigidbody.linearDamping = Mathf.Lerp(rigidbody.linearDamping, dragFactor, Time.deltaTime * dragFactor);
        }
        else rigidbody.linearDamping = 0;
    }

    public void KillOrthogonalVelocity()
    {
        Vector2 forwardVelocity = transform.up * Vector2.Dot(rigidbody.linearVelocity, transform.up);
        Vector2 rightVelocity = transform.right * Vector2.Dot(rigidbody.linearVelocity, transform.right);

        rigidbody.linearVelocity = forwardVelocity + rightVelocity * driftFactor;
    }

    public void Deplete()
    {
        currentEnergy = Mathf.Max(currentEnergy - energyDepletionPerSecond * Time.deltaTime, 0);
        refuelAudioSource.volume = 0;
        updateEnergyDisplay();
    }

    public void Refuel(float rotation) {
        currentEnergy = MathF.Min(currentEnergy + energyGainPerRotation * rotation / 360, maxEnergy);
        updateEnergyDisplay();
        refuelAudioSource.volume = 1;
        
        rigidbody.AddForce(accelerationFactor / 3 * -transform.up, ForceMode2D.Force);
    }

    int grassLayer = 9;

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.layer == grassLayer)
        {
            isInGrass = 1;
        }
    }

    private void OnTriggerExit2D(Collider2D collision)
    {
        if (collision.gameObject.layer == grassLayer)
        {
            isInGrass = 0;
        }
    }

    private void updateEnergyDisplay()
    {
        Color displayColor;
        energySlider.value = currentEnergy;
        if (currentEnergy > maxEnergy/2f)
        {
            displayColor = new Color(0, 255, 0);
            carduino.SetLed(0);
        } else if (currentEnergy > maxEnergy/5f)
        {
            // WHY THE FUCK DON'T YOU ACCEPT 3 FUCKING COLOR CHANNELS ??? TIM SWEENEY IS HELLA BETTER THAN YOU
            // ACTUALLY TIM SWEENEY IS A MENTAL CRAZY PIECE OF SHIT BUT MY ARGUMENT STANDS
            displayColor = new Color(255, 130, 0);
            carduino.SetLed(1);
        } else
        {
            displayColor = new Color(255, 0, 0);
            carduino.SetLed(2);
        }
            energySliderColor.color = displayColor;
            energyText.color = displayColor;
    }

    public void UpdateSFX()
    {
        //Engine SFX
        float velocityMagnitude = rigidbody.linearVelocity.magnitude;

        float desiredEngineVolume = velocityMagnitude * engineVolume;

        desiredEngineVolume = Mathf.Clamp01(desiredEngineVolume);

        engineAudioSource.volume = Mathf.Lerp(engineAudioSource.volume, desiredEngineVolume, Time.deltaTime * 10);

        enginePitch = velocityMagnitude * 0.2f;
        enginePitch = Mathf.Clamp(enginePitch, 0.5f, 2f);

        engineAudioSource.pitch = Mathf.Lerp(engineAudioSource.pitch, enginePitch, Time.deltaTime * 1.5f);

        //Screech SFX
        float lateralVelocity = Vector2.Dot(transform.right, rigidbody.linearVelocity);

        if(Mathf.Abs(lateralVelocity) > 1.5f)
        {
            screechAudioSource.volume = Mathf.Abs(lateralVelocity) * screechVolume;
            screechAudioSource.pitch = Mathf.Abs(lateralVelocity) * screechPitch;
        }
        else screechAudioSource.volume = Mathf.Lerp(screechAudioSource.volume, 0, Time.deltaTime * 2);
    } 
}
