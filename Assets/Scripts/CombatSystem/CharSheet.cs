using UnityEngine;
[CreateAssetMenu(fileName = "NewCharSheet", menuName = "Characters/Character Sheet")]

public class CharSheet : ScriptableObject
{
    public string characterName;
    public int maxHP;
    public int currentHP;

    //МОДИФИКАТОРЫ ХАРАКТЕРИСТИК
    public int strength;
    public int dexterity;
    public int constitution;
    public int intelligence;
    public int wisdom;
    public int charisma;
}