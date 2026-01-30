using UnityEngine;
using UnityEngine.InputSystem;

public class EnableSensors : MonoBehaviour
{
    void Awake()
    {
        // Enable accelerometer in the new Input System
        if (Accelerometer.current != null)
        {
            InputSystem.EnableDevice(Accelerometer.current);
            Debug.Log("ACCELEROMETER ENABLED");
        }
        else
        {
            Debug.LogWarning("NO ACCELEROMETER FOUND");
        }

        // If you ever want gyroscope with the new Input System, you could do:
        // var gyro = UnityEngine.InputSystem.Gyroscope.current;
        // if (gyro != null) InputSystem.EnableDevice(gyro);
        // (commented out for now to avoid ambiguity)
    }
}
