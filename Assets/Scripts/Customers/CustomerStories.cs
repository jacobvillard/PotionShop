using System;
using UnityEngine;

[Serializable]
public sealed class StoryVisit
{
    public string potion, gift;
    public int amount;
    public string greeting, request, wrong, thanks, journal;
}

[Serializable]
public sealed class CustomerStory
{
    public string id, name, bio;
    public StoryVisit[] visits;
}

[Serializable]
public sealed class RegularCustomer
{
    public string name, greeting, wrong, thanks;
}

/// <summary>Customer dialogue and rewards. Edit the text in Assets/Resources/CustomerStories.json.</summary>
[Serializable]
public sealed class CustomerStories
{
    public CustomerStory[] customers = Array.Empty<CustomerStory>();
    public RegularCustomer[] regulars = Array.Empty<RegularCustomer>();

    private static CustomerStories loaded;

    public static CustomerStories Load()
    {
        if (loaded != null) return loaded;
        var file = Resources.Load<TextAsset>("CustomerStories");
        loaded = file != null ? JsonUtility.FromJson<CustomerStories>(file.text) : new CustomerStories();
        return loaded;
    }
}
