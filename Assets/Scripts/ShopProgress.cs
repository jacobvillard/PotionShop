using UnityEngine;

internal static class ShopProgress
{
    internal const string Will = "Shop.WillRead";
    internal const string WillPose = "Shop.WillPose";
    internal const string Mortar = "Shop.Enchantment.Mortar";
    internal const string Oven = "Shop.Enchantment.Oven";

    internal static bool Has(string key) => PlayerPrefs.GetInt(key) == 1;
    internal static bool HasSave => Has(Will) || Has(Mortar) || Has(Oven);

    internal static void Record(string key)
    {
        if (Has(key)) return;
        PlayerPrefs.SetInt(key, 1);
        PlayerPrefs.Save();
    }

    internal static void Clear()
    {
        PlayerPrefs.DeleteKey(Will);
        PlayerPrefs.DeleteKey(WillPose);
        PlayerPrefs.DeleteKey(Mortar);
        PlayerPrefs.DeleteKey(Oven);
        PlayerPrefs.Save();
    }
}
