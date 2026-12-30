using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

public class CreateOfferingAnimation : AnimationAction
{
    private CreateOfferingAction createOfferingAction;
    private Player owner;
    private OfferingType offeringType;
    private int amount;
    private int sourceID;
    private int destinationID;

    private Tween animationTween;
    GameObject offeringObject;

    private Vector3 startPos;
    private Vector3 endPos;
    private Vector3 controlPoint;

    private float duration = 0.65f;
    const float IconGrowBy = 0.12f;       // of the way to the holder: a token from an icon grows out of it by then
    const float IconFlightScale = 1.25f;  // and takes a little longer, so it reads as the icon's
    private bool goldGainShown;
    private Vector3 middleOfScreen = new Vector3(0, 0, 30);

    public Player Owner => owner;
    public OfferingType OfferingType => offeringType;
    public int Amount => amount;

    public CreateOfferingAnimation(GameAction gameAction, Player owner, OfferingType offeringType, int amount, int sourceID, int destinationID) : base(gameAction)
    {
        Stackable = true;

        if (gameAction is CreateOfferingAction)
        {
            createOfferingAction = gameAction as CreateOfferingAction;

            this.owner = owner;
            this.offeringType = offeringType;
            this.amount = amount;
            this.sourceID = sourceID;
            this.destinationID = destinationID;

            if (View.Instance != null)
            {
                ViewPlayer viewOwner = View.Instance.GetViewPlayer(owner);
                if (viewOwner != null && viewOwner.ViewResources != null)
                    viewOwner.ViewResources.QueuePendingCollect(offeringType, amount);
            }
        }
    }



    public override void Play(Action onFinish = null)
    {
        base.Play(onFinish);

        if (createOfferingAction == null)
        {
            CallCallback();
            return;
        }

        ViewTarget viewSource = View.Instance.GetViewTargetByID(sourceID);

        // A dying follower's Bone leaves from its ash, not while the skull is still landing on it.
        if (viewSource is ViewFollower dyingFollower
            && FollowerDeathAnimation.DeferUntilAsh(dyingFollower, () => Launch(dyingFollower)))
            return;

        Launch(viewSource);
    }

    void Launch(ViewTarget viewSource)
    {
        if (viewSource == null && FollowerDeathAnimation.TryGetAshPosition(sourceID, out Vector3 ash))
        {
            // Its follower has already died and gone: leave from where it broke into ash.
            startPos = ash;
        }
        else if (viewSource == null)
        {
            Debug.LogWarning("CreateOfferingAnimation: ViewTarget with ID " + sourceID + " not found.");
            startPos = middleOfScreen;
            //View.Instance.GetViewTargetByID(sourceID);

            //CallCallback();
            //return;
        }
        else
        {
            startPos = viewSource.transform.position;
        }

        // A trinket or buff that makes the offering hands it over itself: it leaves from its icon.
        Vector3 iconPosition = default;
        bool fromIcon = viewSource is ViewPlayer && View.Instance.TryGetBuffPosition(GameAction?.SourceEffect, out iconPosition);
        if (fromIcon)
            startPos = iconPosition;

        ViewTarget destinationTarget = View.Instance.GetViewTargetByID(destinationID);
        if (destinationTarget is ViewPlayer viewPlayer)
        {
            endPos = viewPlayer.ViewResources.GetOfferingPosition(offeringType);
        }
        else if (destinationTarget is ViewRitual)
        {
            endPos = destinationTarget.transform.position;
        }

        Sequence soundEffects = new Sequence();
        float delay = 0.1f;

        if (offeringType == OfferingType.Bone)
        {
            float initialDelay = UnityEngine.Random.Range(0f, 0.12f);
            if (initialDelay > 0f)
                soundEffects.Add(new Tween(null, 0, 1, initialDelay, EaseType.Linear));
        }

		int remaining = Mathf.Max(1, amount);
		for (int i = 0; i < remaining; i++)
		{
			GameObject obj = View.Instance.MakeNewOffering(offeringType);
			obj.transform.position = startPos;
			Vector3 fullSize = obj.transform.localScale;

			Vector3 toEnd = endPos - startPos;
			float distance = toEnd.magnitude;
			if (distance < 0.0001f)
			{
				// Degenerate case: immediately complete this one
				View.Instance.RemoveOffering(obj);
				PlayCollectSound();
				remaining--;
				if (remaining == 0) Complete();
				continue;
			}

            soundEffects.Add(new SequenceAction(PlaySoundEffect));
            soundEffects.Add(new Tween(null, 0, 1, delay, EaseType.Linear));

			Vector3 baseDir = toEnd.normalized;
			// Randomize the initial angle of the curve by rotating the initial tangent
			float angleDeg = UnityEngine.Random.Range(-60f, 60f);
			Vector3 rotatedDir = Quaternion.AngleAxis(angleDeg, new Vector3(0f, 0f, 1f)) * baseDir;
			float controlFactor = UnityEngine.Random.Range(0.35f, 0.65f);
			Vector3 ctrl = startPos + rotatedDir * (distance * controlFactor);

			Sequence seq = new Sequence();
			seq.Add(new Tween(p =>
			{
				// p is already eased (EaseInQuad)
				float tEased = p;
				float omt = 1f - tEased;
				Vector3 pos = omt * omt * startPos + 2f * omt * tEased * ctrl + tEased * tEased * endPos;
				obj.transform.position = pos;
				if (fromIcon) obj.transform.localScale = fullSize * Mathf.Clamp01(0.3f + tEased / IconGrowBy);
			}, 0f, 1f, fromIcon ? duration * IconFlightScale : duration, EaseType.EaseInQuad));
			seq.Add(new SequenceAction(() =>
			{
				View.Instance.RemoveOffering(obj);
				PlayCollectSound();
				remaining--;
				if (remaining == 0) Complete();
			}));
			seq.Start();
		}

        soundEffects.Start();

        // A spell's Scroll is a side note to the cast: let what the spell does next (Panic's attack, a summon)
        // start while it flies. The count still ticks up when it lands.
        if (offeringType == OfferingType.Scroll)
            Complete();
    }

    // private void TweenProgress(float progress)
    // {
    //     // Ease-in (accelerate): quadratic ease-in
    //     float t = progress;
    //     float tEased = t * t;

    //     // Quadratic Bézier interpolation with eased parameter
    //     float oneMinusT = 1f - tEased;
    //     Vector3 pos = oneMinusT * oneMinusT * startPos + 2f * oneMinusT * tEased * controlPoint + tEased * tEased * endPos;
    //     offeringObject.transform.position = pos;
    // }

    private void Complete()
    {
        CallCallback();
    }

    private void PlayCollectSound()
    {
        ViewPlayer viewOwner = owner != null ? View.Instance.GetViewPlayer(owner) : null;
        ViewResources resources = viewOwner != null ? viewOwner.ViewResources : null;

        // Pitch is reserved when the sprite lands; the count ticks up with each queued pulse
        // so simultaneous arrivals reveal one at a time. If the next-turn banner snaps the
        // labels first, the epoch check stops stale pulses from changing the count.
        int countAfter = resources != null
            ? resources.ReserveCollectedOffering(offeringType)
            : 1;
        int epoch = resources != null ? resources.CollectEpoch : 0;

        View.Instance.AudioHandler.QueueOfferingCollect(offeringType, countAfter, () =>
        {
            if (resources != null)
                resources.RevealCollectedOffering(offeringType, epoch);
            // One "+X" for the whole gain, as its first token counts.
            if (resources != null && offeringType == OfferingType.Gold && !goldGainShown)
            {
                goldGainShown = true;
                resources.ShowGoldGain(amount);
            }
        });
    }

    private void PlaySoundEffect()
    {
        switch (offeringType)
        {
            case OfferingType.Crop:
                //View.Instance.AudioHandler.PlaySoundEffect(AudioHandler.SoundEffectType.Crop);
                break;
            case OfferingType.Bone:
                View.Instance.AudioHandler.PlaySoundEffect(AudioHandler.SoundEffectType.Bone);
                break;
            case OfferingType.Blood:
                View.Instance.AudioHandler.PlaySoundEffect(AudioHandler.SoundEffectType.Blood);
                break;
            case OfferingType.Scroll:
                //View.Instance.AudioHandler.PlaySoundEffect(AudioHandler.SoundEffectType.Scroll);
                break;
        }
    }
    protected override void Log()
    {
        Debug.LogWarning("CreateOfferingAnimation: Made " + amount + " " + offeringType.ToString());
    }
}
