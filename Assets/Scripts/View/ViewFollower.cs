using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ViewFollower : ViewCard
{
    [Header("Art Layout")]
    [SerializeField] CardArtLayoutAsset descriptiveArtLayoutAsset;
    [SerializeField] CardArtLayoutAsset statsArtLayoutAsset;
    [SerializeField] CardArtLayoutAsset summaryArtLayoutAsset;
    [SerializeField] CardArtLayoutAsset fullArtLayoutAsset;

    public CardArtLayoutAsset DescriptiveArtLayoutAsset => descriptiveArtLayoutAsset;
    public CardArtLayoutAsset StatsArtLayoutAsset => statsArtLayoutAsset;
    public CardArtLayoutAsset SummaryArtLayoutAsset => summaryArtLayoutAsset;
    public CardArtLayoutAsset FullArtLayoutAsset => fullArtLayoutAsset;

    [Header("Card mode")]
    public GameObject FollowerOnlyRoot;
    public GameObject SpellOnlyRoot;

    [Header("Card base")]
    [SerializeField] Renderer cardBaseRenderer;
    [SerializeField] Material followerMaterial;
    [SerializeField] Material spellMaterial;

    [Header("Highlight")]
    [SerializeField] MeshHighlightSettings followerHighlightSettings;

    public TextMeshPro FollowerText;
    public TextMeshPro AttackText;
    public TextMeshPro HealthText;

    public SpriteRenderer SkullRenderer;

    public GameObject ReminderTextBox;

    public Follower Follower;

    public SpriteRenderer SummaryIcon;
    public SpriteRenderer SummaryLeftArrow;
    public SpriteRenderer SummaryRightArrow;

    public GameObject DamageIcon;
    public TextMeshPro DamageText;

    [SerializeField] DamageIconStroke damageStroke = new DamageIconStroke();

    public GameObject StatDivider;

    private int attack = 0;
    private int health = 0;

    public int DisplayedAttack => attack;
    public int DisplayedHealth => health;

    // Printed stats stay white. Numbers above the printed value are light green; debuffs below it are light red.
    // Health is red whenever it is below the follower's current maximum, even if that is still above the printed base.
    static readonly Color BaseStatColor = Color.white;
    static readonly Color RaisedStatColor = new Color(0.24f, 1f, 0.31f, 1f);
    static readonly Color LoweredStatColor = new Color(1f, 0.25f, 0.15f, 1f);

    // Set by SetStatsSnapshot (play history): colour health against this maximum, not the live one.
    int? snapshotMaxHealth;

    const string PowerUpSoundPath = "Audio/SFX/PowerUp";
    const string PowerDownSoundPath = "Audio/SFX/PowerDown";
    const float StatChangeSoundOverlapWindow = 0.25f;
    const float StatChangeSoundVolume = 0.109f; // the clips are mastered at the shared one-shot level; these sit ~19 dB under it

    static readonly Dictionary<string, AudioClip> statChangeClips = new Dictionary<string, AudioClip>();
    static float nextPowerUpSoundTime;
    static float nextPowerDownSoundTime;

    public void ApplyCardMode(bool isFollower)
    {
        if (FollowerOnlyRoot != null)
            FollowerOnlyRoot.SetActive(isFollower);
        if (SpellOnlyRoot != null)
            SpellOnlyRoot.SetActive(!isFollower);

        ApplyCardBaseMaterial(isFollower);
    }

    void ApplyCardBaseMaterial(bool isFollower)
    {
        if (cardBaseRenderer == null)
            cardBaseRenderer = FindCardBaseRenderer();

        Material material = isFollower ? followerMaterial : spellMaterial;
        if (cardBaseRenderer == null || material == null)
            return;

        cardBaseRenderer.sharedMaterial = material;
    }

    Renderer FindCardBaseRenderer()
    {
        if (CardHolder == null)
            return null;

        Transform cardBasic = CardHolder.transform.Find("CardBasic");
        return cardBasic != null ? cardBasic.GetComponentInChildren<Renderer>() : null;
    }

    public void ResetForPool()
    {
        CleanupNameText();
        snapshotMaxHealth = null;
        SetSkullVisible(false);

        if (Follower != null)
        {
            Follower.OnChange -= CardChanged;
            Follower = null;
        }

        damageStroke.HideImmediate(this, DamageIcon);
        if (FollowerText != null)
            FollowerText.text = string.Empty;
        if (AttackText != null)
            AttackText.color = BaseStatColor;
        if (HealthText != null)
            HealthText.color = BaseStatColor;
        Card = null;
        Target = null;
        OnClick = null;
        SetHighlight(false);
        inDescriptiveMode = false;
        if (StatDivider != null)
            StatDivider.SetActive(false);
    }

    public override void Load(Card cardData, Action<ViewTarget> onClick = null)
    {
        ApplyCardMode(isFollower: true);
        ApplyHighlightSettings(followerHighlightSettings);
        Follower = cardData as Follower;
        if (Follower == null) return;

        Target = Follower;
        base.Load(cardData, onClick);
        if (FollowerText != null)
            FollowerText.text = cardData.GetText();
        SetStats(Follower.BaseAttack, Follower.BaseHealth);

        SummaryIcon.sprite = CardHandler.GetSummaryIcon(Follower);
        SummaryIcon.enabled = SummaryIcon.sprite != null;
        SummaryLeftArrow.enabled = Follower.AffectsAdjacent;
        SummaryRightArrow.enabled = Follower.AffectsAdjacent;

        DamageIcon.SetActive(false);

        Follower.OnChange -= CardChanged;
        Follower.OnChange += CardChanged;

        GetComponent<CardViewRaycastTarget>()?.SetActiveCard(this);
        //Follower.OnRemove -= CardRemoved;
        //Follower.OnRemove += CardRemoved;
        //attack = Follower.GetCurrentAttack();
        //health = Follower.CurrentHealth;
    }

    // Currently Unused
    private void CardRemoved()
    {
        //View.Instance.RemoveViewCard(this);
    }

    private void CardChanged()
    {
        //AttackText.text = Follower.GetCurrentAttack().ToString();
        //HealthText.text = Follower.CurrentHealth.ToString();
    }

    public void ShowMaxStats()
    {
        attack = Follower.GetCurrentAttack();
        health = Follower.MaxHealth;
        ApplyStatText();
    }

    public void SetStats(int newAttack, int newHealth)
    {
        attack = newAttack;
        health = newHealth;
        ApplyStatText();
    }

    /// <summary>
    /// Shows stats as they were at some moment (the play history), coloured against the maximum health of that
    /// moment rather than the follower's current one.
    /// </summary>
    public void SetStatsSnapshot(int newAttack, int newHealth, int maxHealth)
    {
        snapshotMaxHealth = maxHealth;
        SetStats(newAttack, newHealth);
    }

    /// <summary>The damage icon with its number, shown at once without the brush animation.</summary>
    public void ShowDamageImmediate(int damage)
    {
        damageStroke.ShowImmediate(this, DamageIcon, DamageText, damage);
    }

    /// <summary>The death skull, held fully visible (the play history's record of a death).</summary>
    public void SetSkullVisible(bool visible)
    {
        if (SkullRenderer == null)
            return;

        Color color = SkullRenderer.color;
        color.a = visible ? 1f : 0f;
        SkullRenderer.color = color;
    }
    public void ChangeStats(int attackChange, int healthChange)
    {
        attack += attackChange;
        health += healthChange;
        ApplyStatText();
    }
    public void ChangeHealth(int change)
    {
        health += change;
        ApplyStatText();
    }

    void ApplyStatText()
    {
        int baseAttack = Follower != null ? Follower.BaseAttack : attack;
        int baseHealth = Follower != null ? Follower.BaseHealth : health;
        int maxHealth = snapshotMaxHealth ?? (Follower != null ? Follower.MaxHealth : health);

        if (AttackText != null)
        {
            // The view tracks the raw attack (stat animations add deltas to it); the text shows it under any attack cap.
            int shownAttack = Follower != null ? Follower.CapAttack(attack) : attack;
            AttackText.text = shownAttack.ToString();
            AttackText.color = StatColor(shownAttack, baseAttack);
        }

        if (HealthText != null)
        {
            HealthText.text = health.ToString();
            HealthText.color = HealthStatColor(health, baseHealth, maxHealth);
        }
    }

    static Color StatColor(int value, int baseValue)
    {
        if (value > baseValue)
            return RaisedStatColor;
        if (value < baseValue)
            return LoweredStatColor;
        return BaseStatColor;
    }

    // Missing health against the current maximum is damage, so it stays red even when the number is still above the printed base.
    // At full health, a raised maximum is green and a lowered maximum is red.
    static Color HealthStatColor(int value, int baseValue, int maxHealth)
    {
        if (value < maxHealth)
            return LoweredStatColor;
        return StatColor(value, baseValue);
    }

    // Green and PowerUp when the stats rise overall, red and PowerDown when they fall.
    // A wave of changes shares one sting. onComplete runs once the tint has faded, matching the sting.
    public bool PlayStatChangeFeedback(int attackChange, int healthChange, Action onComplete)
    {
        if (attackChange == 0 && healthChange == 0)
            return false;

        bool buff = attackChange + healthChange > 0;
        AudioClip clip = LoadStatChangeClip(buff ? PowerUpSoundPath : PowerDownSoundPath);
        PlayStatChangeSound(buff, clip);

        float duration = clip != null && clip.length > 0f ? clip.length/2f : 1f;
        VfxLibrary.StatChangeTint(buff, duration).Play(new VfxContext(null, this), onComplete);
        return true;
    }

    static void PlayStatChangeSound(bool buff, AudioClip clip)
    {
        if (clip == null || View.Instance == null || View.Instance.AudioHandler == null)
            return;

        float now = Time.unscaledTime;
        if (buff)
        {
            if (now < nextPowerUpSoundTime) return;
            nextPowerUpSoundTime = now + StatChangeSoundOverlapWindow;
        }
        else
        {
            if (now < nextPowerDownSoundTime) return;
            nextPowerDownSoundTime = now + StatChangeSoundOverlapWindow;
        }

        View.Instance.AudioHandler.PlayOneShot(clip, StatChangeSoundVolume);
    }

    static AudioClip LoadStatChangeClip(string path)
    {
        if (!statChangeClips.TryGetValue(path, out AudioClip clip))
        {
            clip = Resources.Load<AudioClip>(path);
            if (clip == null)
                Debug.LogWarning("ViewFollower: missing sound Resources/" + path);
            statChangeClips[path] = clip;
        }
        return clip;
    }

    protected override CardArtLayoutAsset GetArtLayoutAsset(bool descriptiveMode)
    {
        if (descriptiveMode)
            return descriptiveArtLayoutAsset;

        return HasSummaryText() ? summaryArtLayoutAsset : statsArtLayoutAsset;
    }

    protected bool HasSummaryText() =>
        Follower != null && Follower.Icon != IconType.None;

    void UpdateStatDividerVisibility()
    {
        if (StatDivider == null)
            return;

        StatDivider.SetActive(IsInDescriptiveMode || HasSummaryText());
    }

    public override void UpdateText()
    {
        if (FollowerText == null || Card == null)
            return;

        string text = Card.GetText();
        if (FollowerText.text != text)
            FollowerText.text = text;
    }

    public override void SetDescriptiveMode(bool value)
    {
        if (Card == null) return;

        ReminderTextBox.SetActive(Card.Text != string.Empty);
        if (value) UpdateText(); // some texts change on the board (a Pithos says what it holds)

        base.SetDescriptiveMode(value);
        UpdateStatDividerVisibility();
    }

    public void ShowDamage(int damage)
    {
        damageStroke.Show(this, DamageIcon, DamageText, damage);
    }

    public void HideDamage()
    {
        damageStroke.Hide(this, DamageIcon, DamageText);
    }
}
