using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

[TestFixture]
public class SkillRegistryTests
{
    private SkillRegistry registry;
    private List<GameObject> createdObjects;

    [SetUp]
    public void SetUp()
    {
        registry = ScriptableObject.CreateInstance<SkillRegistry>();
        createdObjects = new List<GameObject>();
    }

    [TearDown]
    public void TearDown()
    {
        foreach (var go in createdObjects)
            if (go != null) Object.DestroyImmediate(go);
        if (registry != null) Object.DestroyImmediate(registry);
    }

    [Test]
    public void GetID_AndGetByID_AreInverses()
    {
        var melee0 = NewSkill("Melee0");
        var melee1 = NewSkill("Melee1");
        var ranged0 = NewSkill("Ranged0");
        var magic0 = NewSkill("Magic0");

        Populate("meleeSkills", melee0, melee1);
        Populate("rangedSkills", ranged0);
        Populate("magicSkills", magic0);

        // IDs are assigned in flat layout: melee block, then ranged, then magic.
        Assert.AreEqual(0, registry.GetID(melee0));
        Assert.AreEqual(1, registry.GetID(melee1));
        Assert.AreEqual(2, registry.GetID(ranged0));
        Assert.AreEqual(3, registry.GetID(magic0));

        Assert.AreEqual(melee0, registry.GetByID(0));
        Assert.AreEqual(melee1, registry.GetByID(1));
        Assert.AreEqual(ranged0, registry.GetByID(2));
        Assert.AreEqual(magic0, registry.GetByID(3));
    }

    [Test]
    public void GetID_OfUnregisteredPrefab_ReturnsNegativeOne()
    {
        Populate("meleeSkills", NewSkill("Known"));
        var unknown = NewSkill("Unknown");

        Assert.AreEqual(-1, registry.GetID(unknown));
    }

    [Test]
    public void GetByID_OutOfRange_ReturnsNull()
    {
        Populate("meleeSkills", NewSkill("Only"));

        Assert.IsNull(registry.GetByID(-1));
        Assert.IsNull(registry.GetByID(99));
    }

    [Test]
    public void GetForWeaponType_ReturnsTheTypePool()
    {
        var melee = NewSkill("M");
        var ranged = NewSkill("R");
        var magic = NewSkill("Mg");
        Populate("meleeSkills", melee);
        Populate("rangedSkills", ranged);
        Populate("magicSkills", magic);

        Assert.Contains(melee, registry.GetForWeaponType(WeaponType.Melee));
        Assert.Contains(ranged, registry.GetForWeaponType(WeaponType.Ranged));
        Assert.Contains(magic, registry.GetForWeaponType(WeaponType.Magic));
        Assert.IsFalse(registry.GetForWeaponType(WeaponType.Melee).Contains(ranged));
    }

    private GameObject NewSkill(string name)
    {
        var go = new GameObject(name);
        createdObjects.Add(go);
        return go;
    }

    private void Populate(string fieldName, params GameObject[] entries)
    {
        var field = typeof(SkillRegistry).GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
        field.SetValue(registry, new List<GameObject>(entries));
    }
}
