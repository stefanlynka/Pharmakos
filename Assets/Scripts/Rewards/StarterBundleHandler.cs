using System.Collections;

using System.Collections.Generic;

using UnityEngine;



public class StarterBundleHandler : MonoBehaviour

{

    public Camera StarterBundleCamera;

    public List<StarterBundleBucket> BundleBuckets = new List<StarterBundleBucket>();

    public List<StarterBundle> StarterBundles = new List<StarterBundle>();

    public Dictionary<ViewTarget, StarterBundleBucket> BucketsByTarget = new Dictionary<ViewTarget, StarterBundleBucket>();



    public StarterBundleBucket SelectedBucket;



    public void Load()
    {
        Camera selectionCamera = StarterBundleCamera;
        if (selectionCamera == null)
            selectionCamera = GetComponentInChildren<Camera>(true);

        if (View.Instance.MenuSelectionHandler != null)
            View.Instance.MenuSelectionHandler.Activate(selectionCamera, () => false, blockAfterClick: false, showCardPopups: true);



        StarterBundles = Controller.Instance.ProgressionHandler.GetStarterBundles();



        for (int i = 0; i < 3; i++)

        {

            BundleBuckets[i].Load(StarterBundles[i], BundleClicked);

            BucketsByTarget[BundleBuckets[i].ViewTarget] = BundleBuckets[i];

        }



        SelectedBucket = BundleBuckets[0];

        BundleBuckets[0].SetSelected(true);

    }



    public void Continue()

    {

        // Add cards to deck

        Controller.Instance.AddCardsToPlayerDeck(SelectedBucket.StarterBundle.Cards);

        // Add ritual

        Controller.Instance.SetRituals(null, SelectedBucket.StarterBundle.Ritual);

        // Add trinket

        Controller.Instance.AddTrinket(SelectedBucket.StarterBundle.Trinket);



        //Controller.Instance.HideStarterBundleScreen();

        BossBoons.NoteDevotionsNotTaken(StarterBundles.FindAll(b => b != SelectedBucket.StarterBundle).ConvertAll(b => b.Trinket));

        // Any boss boons (or Styx trinkets) unlocked: the player picks what to bring first.
        if (BossBoons.Offered().Count > 0)
            Controller.Instance.GoToStyxTrinketSelectScreen();
        else
            Controller.Instance.StartGame();

    }

    public void Hide()

    {

        if (View.Instance != null && View.Instance.MenuSelectionHandler != null)

            View.Instance.MenuSelectionHandler.Deactivate();

        gameObject.SetActive(false);

    }



    public void BundleClicked(ViewTarget viewTarget)

    {

        if (BucketsByTarget.ContainsKey(viewTarget))

        {

            for (int i = 0; i < 3; i++)

            {

                BundleBuckets[i].SetSelected(false);

            }



            SelectedBucket = BucketsByTarget[viewTarget];

            BucketsByTarget[viewTarget].SetSelected(true);

        }

    }

}





public class StarterBundle

{

    public Ritual Ritual;

    public List<Card> Cards = new List<Card>();

    public Trinket Trinket;



    public StarterBundle(Ritual ritual, List<Card> cards, Trinket trinket)

    {

        Ritual = ritual;

        Cards = cards;

        Trinket = trinket;

    }

}



