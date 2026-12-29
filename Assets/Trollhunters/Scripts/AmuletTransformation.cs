using UnityEngine;

public class AmuletTransformation : MonoBehaviour
{
    public bool eclipseMode = false;
    public GameObject daylightArmor;
    public GameObject eclipseArmor;

    public void SwitchMode()
    {
        eclipseMode = !eclipseMode;

        if (daylightArmor != null)
            daylightArmor.SetActive(!eclipseMode);

        if (eclipseArmor != null)
            eclipseArmor.SetActive(eclipseMode);
    }
}