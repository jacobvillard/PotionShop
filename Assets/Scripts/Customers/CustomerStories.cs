using System;
using UnityEngine;

[Serializable]
public sealed class StoryVisit
{
    public string potion, gift;
    public int amount;
    public string greeting, request, wrong, thanks, journal;
    [Tooltip("This visit waits until every formula in the Potiondex has been brewed.")]
    public bool afterAll;
    [Tooltip("An UncleEnding keepsake id the customer hands over, or empty.")]
    public string keepsake;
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
    [Tooltip("Only comes in after this destiny is chosen with Liquid Fate. Empty for everyone else.")]
    public string fate;
    [Tooltip("A recipe they order about half the time, once it has been brewed.")]
    public string favourite;
    [Tooltip("More greetings and thanks, picked at random with the first ones.")]
    public string[] greetings, thanksMore;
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
