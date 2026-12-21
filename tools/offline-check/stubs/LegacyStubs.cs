// Stuby legacy tříd z Assembly-CSharp, na které odkazují legacy skripty zahrnuté do kontroly typů
// (Assets/Scripts/Battle/Player.cs). Jen podpisy, které ten skript používá.
public class StatsManager : UnityEngine.MonoBehaviour
{
    public int DmgModifierUnitary;
    public float DmgModifierPercent;
    public int Defense;
}

public class Enemy : UnityEngine.MonoBehaviour
{
    public void DmgToMe(float GainedDmg) { }
}
