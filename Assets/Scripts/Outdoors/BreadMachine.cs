using Shredmancer.Drinks;
using Shredmancer.Room;
using Shredmancer.Story;
using TMPro;
using UnityEngine;

namespace Shredmancer.Outdoors
{
    // Sells a slice of bread for the ducks, next to the path at the west end of the bridge. What it costs follows the race
    // for Mayor (ParkRules.BreadPrice). Once Abel is the Mayor, a sign stands in its place.
    public class BreadMachine : RoomSpot
    {
        const float Place = 118f, FromPath = -2.25f; // degrees around the pond's path, and metres to its inside

        TextMeshPro price;
        GameObject sign;

        public static Vector3 Stand => ParkMap.OnPath(false, Place, -0.9f); // in front of it

        public static BreadMachine Build(Transform parent)
        {
            Vector3 at = ParkMap.OnPath(false, Place, FromPath), front = at - ParkMap.Pond;
            front.y = 0f;
            Transform root = DuckParts.Group("Bread machine", parent);
            root.SetPositionAndRotation(at, Quaternion.LookRotation(front));
            Color iron = new Color(0.13f, 0.14f, 0.15f), red = new Color(0.52f, 0.11f, 0.09f);

            DuckParts.Put("Foot", root, DrinkModel.Turned(new Vector2(0.2f, -0.05f), new Vector2(0.18f, 0.05f), new Vector2(0.06f, 0.09f), new Vector2(0.045f, 0.74f)), iron, 0.4f);
            Part("Box", DuckParts.Box(new Vector3(0.44f, 0.58f, 0.3f)), red, 0.45f, new Vector3(0f, 0.72f, 0f));
            Part("Lid", DuckParts.Box(new Vector3(0.5f, 0.04f, 0.36f)), iron, 0.4f, new Vector3(0f, 1.3f, 0f));
            Part("Front", DuckParts.Picture(0.42f, 0.56f), Color.white, 0.3f, new Vector3(0f, 1.01f, 0.152f), Resources.Load<Texture2D>("Park/BreadMachine"));
            Part("Tray", DuckParts.Box(new Vector3(0.24f, 0.025f, 0.11f)), iron, 0.4f, new Vector3(0f, 0.75f, 0.2f));
            DuckParts.Limb("Crank", root, new Vector3(0.133f, 0.958f, 0.15f), new Vector3(0.133f, 0.958f, 0.19f), 0.022f, iron, 0.5f, 0);
            DuckParts.Limb("Crank handle", root, new Vector3(0.173f, 0.978f, 0.2f), new Vector3(0.093f, 0.938f, 0.2f), 0.011f, iron, 0.5f, 0);
            Transform slice = DuckParts.Bread(DuckParts.Slice.Whole, root, 0); // you can tell from across the pond what it sells
            slice.localPosition = new Vector3(0f, 1.49f, 0f);
            slice.localScale = Vector3.one * 3f;

            var spot = root.gameObject.AddComponent<BreadMachine>();
            spot.boxCentre = new Vector3(0f, 1f, 0f);
            spot.boxSize = new Vector3(0.6f, 1.5f, 0.6f);
            spot.price = new GameObject("Price").AddComponent<TextMeshPro>();
            spot.price.transform.SetParent(root, false);
            spot.price.transform.localPosition = new Vector3(-0.049f, 0.96f, 0.156f);
            spot.price.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // you read it looking at the machine
            spot.price.rectTransform.sizeDelta = new Vector2(0.24f, 0.12f);
            spot.price.alignment = TextAlignmentOptions.Center;
            spot.price.fontStyle = FontStyles.Bold;
            spot.price.fontSize = 0.9f;
            spot.price.color = new Color(0.15f, 0.06f, 0.05f);
            Solid(root.gameObject, new Vector3(0f, 0.75f, 0f), new Vector3(0.46f, 1.5f, 0.34f));

            // dDd's sign, for when Abel is the Mayor.
            Transform post = DuckParts.Group("No feeding sign", parent);
            post.SetPositionAndRotation(root.position, root.rotation);
            DuckParts.Put("Post", post, DuckParts.Box(new Vector3(0.07f, 1.8f, 0.07f)), iron, 0.4f);
            DuckParts.Put("Board", post, DuckParts.Box(new Vector3(0.66f, 0.66f, 0.02f)), iron, 0.4f).localPosition = new Vector3(0f, 1.1f, 0.045f);
            DuckParts.Put("Sign", post, DuckParts.Picture(0.64f, 0.64f), Color.white, 0.3f, 0, Resources.Load<Texture2D>("Park/NoFeeding")).localPosition = new Vector3(0f, 1.43f, 0.057f);
            Solid(post.gameObject, new Vector3(0f, 0.9f, 0f), new Vector3(0.2f, 1.8f, 0.2f));
            spot.sign = post.gameObject;
            return spot;

            void Part(string name, Mesh mesh, Color colour, float smooth, Vector3 place, Texture2D picture = null)
                => DuckParts.Put(name, root, mesh, colour, smooth, 0, picture).localPosition = place;
        }

        static void Solid(GameObject thing, Vector3 middle, Vector3 size)
        {
            var box = thing.AddComponent<BoxCollider>();
            box.center = middle;
            box.size = size;
        }

        // CLAUDE WROTE THESE: placeholders
        public void Refresh()
        {
            int cost = ParkRules.BreadPrice;
            price.text = cost == 0 ? "FREE" : "$" + cost;
            prompt = cost == 0 ? "take bread for the ducks    free" : "buy bread for the ducks    $" + cost;
            whyNot = () => PlayerSave.Current.bread > 0 ? "You still have bread."
                : PlayerSave.Current.cash < ParkRules.BreadPrice ? "You don't have $" + ParkRules.BreadPrice + "." : null;
            gameObject.SetActive(Race.Mayor != Candidate.Abel);
            sign.SetActive(Race.Mayor == Candidate.Abel);
        }

        public override void Use(RoomPlayer player)
        {
            PlayerSave.Current.cash -= ParkRules.BreadPrice;
            PlayerSave.Current.bread = ParkRules.BreadThrows;
            PlayerSave.Current.Save();
            player.hud.ShowWallet();
            player.hud.Say("Click to tear a piece off, and click again to throw it in the pond.");
        }
    }
}
