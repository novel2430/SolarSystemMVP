using UnityEngine;
using TMPro;

public class ChoosePlanetDropDown : MonoBehaviour
{
    public TMP_Dropdown dropdownPlanetA;

    public TMP_Dropdown dropdownPlanetB;

    private PlanetId chooseA = PlanetId.Earth;
    private PlanetId chooseB = PlanetId.Venus;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        dropdownPlanetA.onValueChanged.AddListener(OnDropdownAValueChanged);
        dropdownPlanetB.onValueChanged.AddListener(OnDropdownBValueChanged);
    }

    // Update is called once per frame
    void Update()
    {

    }

    void OnDropdownAValueChanged(int index)
    {
        chooseA = (PlanetId)index;
    }

    void OnDropdownBValueChanged(int index)
    {
        chooseB = (PlanetId)index;
    }

    public PlanetId GetPlanetAID()
    {
        return chooseA;
    }

    public PlanetId GetPlanetBID()
    {
        return chooseB;
    }

    public void SetPlanetA(PlanetId planetId)
    {
        dropdownPlanetA.value = (int)planetId;
    }

    public void SetPlanetB(PlanetId planetId)
    {
        dropdownPlanetB.value = (int)planetId;
    }
}
