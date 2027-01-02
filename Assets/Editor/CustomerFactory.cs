using Shredmancer.Characters;
using Shredmancer.Hustle;
using Shredmancer.Store;
using Shredmancer.Story;
using UnityEditor;
using UnityEngine;
using static Shredmancer.EditorTools.PracticeRoomKit;

namespace Shredmancer.EditorTools
{
    // Uncle Jay and Sledge Jackson, and where everybody in the J business is on the street.
    // Their numbers are in Scripts/Hustle/HustleRules, their words in StreamingAssets/Talk.
    public static partial class CharacterFactory
    {
        // Wide, soft and in no hurry. He'd look at home next to a barbecue, and nobody asks what else he does.
        public static WindmillBody UncleJay()
        {
            var shape = new BodyShape(height: 1.05f, torso: 1.26f, shoulders: 1.32f, hips: 1.05f, arms: 1.45f, legs: 1.3f, belly: 0.62f, neck: 1.35f, head: 1.08f);
            Material skin = Plain("Jay Skin", new Color(0.70f, 0.475f, 0.335f), 0f, 0.3f);
            Material red = Plain("Jay Sleeve", new Color(0.60f, 0.13f, 0.115f), 0f, 0.15f);
            Material gold = Plain("Jay Gold", new Color(0.88f, 0.66f, 0.26f), 0.75f, 0.8f);
            Mesh ring = SavedMesh("Ring", OutfitMeshes.Ring());
            WindmillBody jay = MetalheadBuilder.Build(new MetalheadLook
            {
                name = "Uncle Jay",
                head = Face("Jay Open Face", "UncleJay/UncleJay_NoMouth_BaseColor.png", "UncleJay/UncleJay_NoMouth_Normal.png", 0.3f),
                eyes = new EyeLook(EyeFamily.Round, new Color(0.36f, 0.22f, 0.11f), new Color(0.88f, 0.83f, 0.77f)),
                eyeMesh = SavedMesh("Eye Patch", CharacterMeshes.EyePatch()),
                eye = EyeLayer(),
                irisSize = 28f,
                eyeOffset = new Vector2(0f, 4f),
                mouths = Mouths("Jay", "Smile", "Closed", "Talk", "Ooh", "Ah", "Laugh", "Roar"),
                mouthMesh = SavedMesh("Mouth Patch", CharacterMeshes.MouthPatch()),
                mouth = MouthLayer(),
                clothes = red,
                torso = red,
                skin = skin,
                trousers = Plain("Jay Chinos", new Color(0.50f, 0.42f, 0.29f), 0f, 0.15f),
                metal = gold,
                boots = Plain("Jay Slippers", new Color(0.24f, 0.13f, 0.08f), 0f, 0.35f),
                headMesh = SavedMesh("Head", CharacterMeshes.Head()),
                spikeMesh = SavedMesh("Spike", CharacterMeshes.Spike()),
                shape = shape,
                hairLength = 0f, // painted, he keeps it short
                standingLean = -3f,
                bareArms = true,
                noBelt = true,
            });
            Mesh shirt = PersonClothes.Top(jay, -0.08f, 0.014f, 0.7f, 0f);
            Dress(jay, SavedMesh("Jay Shirt", shirt), Printed("Jay Shirt", "UncleJay/Shirt.png", 0.15f));

            // One thin chain, one ring, one watch. Never more than that.
            Chain(jay.hips, shirt, gold);
            Transform wrist = MetalheadBuilder.Pivot("Watch", jay.arms[0].lower, Vector3.zero);
            float around = jay.arms[0].thickness * 1.7f + 0.012f;
            Add(ring, "Strap", wrist, gold, new Vector3(0f, 0.09f, 0f), new Vector3(around, 0.5f, around));
            Add(ring, "Ring", jay.arms[1].end, gold, new Vector3(0.12f, 0.30f, 0f), new Vector3(0.62f, 1.1f, 0.62f));

            // Sunglasses, pushed up. He hasn't needed them since this morning.
            Transform skull = jay.neck.Find("Head");
            Material lens = Plain("Jay Lenses", new Color(0.05f, 0.035f, 0.03f), 0.2f, 0.95f);
            for (int side = -1; side <= 1; side += 2)
            {
                Quaternion towards = Quaternion.Euler(-47f, side * 20f, 0f);
                Transform glass = Add(Primitive(PrimitiveType.Sphere), "Lens", skull, lens, towards * new Vector3(0f, 0f, 0.515f), new Vector3(0.27f, 0.19f, 0.05f));
                glass.localRotation = towards;
                Add(ring, "Rim", skull, gold, towards * new Vector3(0f, 0f, 0.52f), new Vector3(0.28f, 0.3f, 0.20f)).localRotation = towards * Quaternion.Euler(90f, 0f, 0f);
                Stick("Glasses leg", skull, gold, new Vector3(side * 0.31f, 0.36f, 0.22f), new Vector3(side * 0.485f, 0.09f, -0.02f), 0.018f);
            }
            Stick("Glasses bridge", skull, gold, new Vector3(-0.05f, 0.385f, 0.36f), new Vector3(0.05f, 0.385f, 0.36f), 0.02f);
            jay.Pose(0f, 0f, 0f);
            return jay;
        }

        // All height and hair. The flannel is older than the band shirt, and the band shirt is unreadable.
        public static WindmillBody SledgeJackson()
        {
            var shape = new BodyShape(height: 1.2f, torso: 0.84f, shoulders: 0.94f, waist: 0.9f, arms: 0.74f, legs: 0.74f, legLength: 1.14f, neck: 0.85f, head: 0.98f);
            Material skin = Plain("Sledge Skin", new Color(0.87f, 0.68f, 0.57f), 0f, 0.25f);
            Material black = Plain("Sledge Shirt Plain", new Color(0.12f, 0.11f, 0.13f), 0f, 0.12f);
            Material flannel = Printed("Sledge Flannel", "SledgeJackson/Flannel.png", 0.08f);
            Material sleeve = Printed("Sledge Flannel Sleeve", "SledgeJackson/FlannelSleeve.png", 0.08f);
            WindmillBody sledge = MetalheadBuilder.Build(new MetalheadLook
            {
                name = "Sledge Jackson",
                head = Face("Sledge Open Face", "SledgeJackson/SledgeJackson_NoMouth_BaseColor.png", "SledgeJackson/SledgeJackson_NoMouth_Normal.png", 0.25f),
                eyes = new EyeLook(EyeFamily.Round, new Color(0.42f, 0.55f, 0.46f)),
                eyeMesh = SavedMesh("Eye Patch", CharacterMeshes.EyePatch()),
                eye = EyeLayer(),
                irisSize = 27f,
                eyeOffset = new Vector2(0f, 1f),
                mouths = Mouths("Sledge", "Smirk", "Closed", "Talk", "Ooh", "Ah", "Laugh", "Sneer"),
                mouthMesh = SavedMesh("Mouth Patch", CharacterMeshes.MouthPatch()),
                mouth = MouthLayer(),
                clothes = black,
                torso = black,
                skin = skin,
                trousers = Printed("Sledge Jeans", "People/Trousers Ripped Denim.png", 0.12f),
                metal = Plain("Spikes and Bullets", new Color(0.78f, 0.66f, 0.40f), 0.75f, 0.6f),
                boots = Printed("Sledge Checkers", "SledgeJackson/Checkers.png", 0.2f),
                headMesh = SavedMesh("Head", CharacterMeshes.Head()),
                spikeMesh = SavedMesh("Spike", CharacterMeshes.Spike()),
                shape = shape,
                hairLength = 0f, // see GrowHair below
                standingLean = 3f,
                bareArms = true,
                noBelt = true,
            });
            Dress(sledge, SavedMesh("Sledge Shirt", PersonClothes.Top(sledge, -0.06f, 0.012f, 0.6f, 0f)), Printed("Sledge Shirt", "People/Shirt Unreadable.png", 0.12f));
            Add(SavedMesh("Sledge Flannel", PersonClothes.Top(sledge, -0.115f, 0.032f, 0.8f, 0.2f)), "Flannel", sledge.hips, flannel, Vector3.zero, Vector3.one);
            Material rubber = Plain("Sledge Soles", new Color(0.86f, 0.83f, 0.76f), 0f, 0.3f);
            for (int i = 0; i < 2; i++)
            {
                WindmillBody.Limb arm = sledge.arms[i], leg = sledge.legs[i];
                arm.thickness += 0.010f; // the cloth is wider than the arm
                arm.upper.GetComponent<Renderer>().sharedMaterial = arm.lower.GetComponent<Renderer>().sharedMaterial = sleeve;
                // Flat, low shoes with a white rubber edge. The foot is a capsule that points forward, so -Z is down.
                leg.end.localScale = new Vector3(0.125f, 0.16f, 0.115f);
                Add(Primitive(PrimitiveType.Capsule), "Sole", leg.end, rubber, new Vector3(0f, 0f, 0.36f), new Vector3(1.07f, 1.03f, 0.42f));
            }

            var hair = new HairStyle { line = HairLines.Full, type = HairType.Wavy, roots = new Color(0.31f, 0.155f, 0.07f), tips = new Color(0.66f, 0.41f, 0.20f) };
            hair.Set(null, 0.60f);
            hair.Set(d => d.z > 0.30f && d.y > 0.30f, 0.50f);
            var grow = sledge.gameObject.AddComponent<GrowHair>();
            grow.body = sledge;
            grow.style = hair;
            sledge.Pose(0f, 0f, 0f);
            return sledge;
        }

        // In the uniform of Animal Kingdom: red shirt, apron, and a hat with a crown on it.
        public static WindmillBody VargothAtWork()
        {
            Material red = Plain("Kingdom Uniform", new Color(0.66f, 0.07f, 0.06f), 0f, 0.15f), gold = Plain("Kingdom Gold Paper", new Color(0.90f, 0.66f, 0.18f), 0.1f, 0.4f);
            MetalheadLook look = VargothLook();
            look.name = "Vargoth at work";
            look.torso = red;
            look.spikedGauntlets = false;
            look.noBelt = true;
            WindmillBody vargoth = MetalheadBuilder.Build(look);
            Dress(vargoth, SavedMesh("Kingdom Shirt", PersonClothes.Top(vargoth, -0.06f, 0.012f, 0.5f, 0f)), red);
            Material apron = CutAway(Printed("Kingdom Apron", "Vargoth/KingdomApron.png", 0.12f));
            Add(SavedMesh("Kingdom Apron", PersonClothes.Top(vargoth, -0.115f, 0.026f, 0.55f, 0f)), "Apron", vargoth.hips, apron, Vector3.zero, Vector3.one);
            foreach (WindmillBody.Limb arm in vargoth.arms) arm.upper.GetComponent<Renderer>().sharedMaterial = red;

            // The head is a ball that's 1 wide.
            Transform hat = MetalheadBuilder.Pivot("Hat", vargoth.neck.Find("Head"), Vector3.zero);
            hat.localRotation = Quaternion.Euler(-7f, 0f, 3f);
            var dome = new Vector2[9];
            for (int i = 0; i < dome.Length; i++)
            {
                float up = Mathf.Lerp(20f, 90f, i / (dome.Length - 1f)) * Mathf.Deg2Rad;
                dome[i] = new Vector2(Mathf.Cos(up) * 0.56f, Mathf.Sin(up) * 0.60f);
            }
            Add(SavedMesh("Kingdom Hat", PracticeRoomMeshes.Turned(dome, 28, 0f, 2620)), "Dome", hat, red, Vector3.zero, Vector3.one);
            Add(SavedMesh("Kingdom Hat Brim", PracticeRoomMeshes.Cushion(new Vector3(0.84f, 0.05f, 0.66f), 1.4f, 0f, 2621, 0.5f)), "Brim", hat, red, new Vector3(0f, 0.17f, 0.50f), Vector3.one).localRotation = Quaternion.Euler(10f, 0f, 0f);
            Mesh spike = SavedMesh("Spike", CharacterMeshes.Spike());
            for (int i = -2; i <= 2; i++)
            {
                Transform point = Add(spike, "Crown", hat, gold, Quaternion.Euler(0f, i * 13f, 0f) * new Vector3(0f, 0.27f, 0.525f), new Vector3(0.11f, i == 0 ? 0.24f : 0.19f, 0.05f));
                point.localRotation = Quaternion.Euler(-24f, i * 13f, 0f);
            }
            return vargoth;
        }

        static void Dress(WindmillBody body, Mesh cut, Material cloth)
        {
            foreach (Transform part in body.hips)
                if (PersonClothes.IsBody(part.name)) part.GetComponent<Renderer>().enabled = false;
            Add(cut, "Shirt", body.hips, cloth, Vector3.zero, Vector3.one);
        }

        // Hangs from the neck and lies on the shirt, whatever shape is under it.
        static void Chain(Transform hips, Mesh shirt, Material gold)
        {
            const int Links = 18;
            const float Neck = 0.105f, Top = 0.745f, Low = 0.575f;
            Vector3[] corners = shirt.vertices;
            int[] triangles = shirt.triangles;
            Vector3 last = Vector3.zero;
            for (int i = 0; i <= Links; i++)
            {
                float across = i * 2f / Links - 1f; // -1 to 1
                Vector3 at = OnShirt(across * Neck, Mathf.Lerp(Low, Top, Mathf.Pow(Mathf.Abs(across), 2.2f)));
                if (i > 0) Stick("Chain", hips, gold, last, at, 0.011f);
                last = at;
            }

            Vector3 OnShirt(float x, float y)
            {
                float front = 0f;
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    Vector3 a = corners[triangles[i]], b = corners[triangles[i + 1]] - a, c = corners[triangles[i + 2]] - a;
                    float area = b.x * c.y - b.y * c.x;
                    if (Mathf.Abs(area) < 1e-7f) continue;
                    float u = ((x - a.x) * c.y - (y - a.y) * c.x) / area, v = (b.x * (y - a.y) - b.y * (x - a.x)) / area;
                    if (u >= 0f && v >= 0f && u + v <= 1f) front = Mathf.Max(front, a.z + u * b.z + v * c.z);
                }
                return new Vector3(x, y, front + 0.004f);
            }
        }

        static void Stick(string name, Transform parent, Material material, Vector3 from, Vector3 to, float thick) =>
            Add(Primitive(PrimitiveType.Cylinder), name, parent, material, (from + to) * 0.5f, new Vector3(thick, (to - from).magnitude * 0.5f, thick)).localRotation = Quaternion.FromToRotation(Vector3.up, to - from);
    }

    // Puts them where they belong.
    public static class Customers
    {
        const float Pavement = 0.12f;

        // On the end of the couch that's closest to the door, with an arm along the back of it.
        public static WindmillBody PutJay(Transform house, Transform spots, Transform couch, float floor)
        {
            WindmillBody jay = CharacterFactory.UncleJay();
            jay.transform.SetParent(house, false);
            Transform seat = Group("Jay's seat", spots, couch.TransformPoint(new Vector3(0.42f, 0.485f, 0.60f)), couch.eulerAngles.y);
            Lounger lounger = Lounger.Sit(jay, seat, floor);
            lounger.lean = -21f;
            lounger.hands = new[] { new Vector3(-0.74f, 1.22f, -0.36f), new Vector3(0.27f, 1.03f, 0.32f) };
            lounger.elbows[0] = new Vector3(-0.4f, -1f, -0.2f);
            lounger.ankles[0] += new Vector3(-0.09f, 0f, 0.14f); // all the room in the world
            lounger.ankles[1] += new Vector3(0.10f, 0f, -0.02f);
            lounger.knees[0].x -= 0.3f;
            lounger.knees[1].x += 0.3f;
            lounger.Pose(0f);

            var spot = VenueSetup.Spot<JaySpot>(spots, "Uncle Jay", seat.position + Vector3.up * 0.45f, new Vector3(1.0f, 1.2f, 0.95f));
            spot.body = jay;
            return jay;
        }

        public static void PutOnStreet(Transform street, Transform spots)
        {
            // Sledge: past the hall, where the street stops. That's as far from Jay's as you can walk.
            WindmillBody sledge = CharacterFactory.SledgeJackson();
            sledge.transform.SetParent(street, false);
            Transform place = Group("Sledge's wall", spots, new Vector3(16.3f, Pavement, 5.33f), 180f);
            Lounger.LeanOnWall(sledge, place);
            Block(sledge.gameObject);
            Buyer(spots, "sledge", place, false, new Vector3(0.9f, 2.4f, 1.0f), street).body = sledge;

            Buyer(spots, "linda", Group("Linda's bench", spots, new Vector3(-2.75f, Pavement + BenchTop, -3.73f), 0f), true, new Vector3(0.9f, 1.5f, 1.0f), street);
        }

        // At the bass amp in Sledge's unit. Only once you're in the band, and after work: see Days/Routines.
        public static void PutSammie(Transform street, Transform spots)
        {
            WindmillBody sammie = CharacterFactory.SammieRockbottom();
            sammie.transform.SetParent(street, false);
            Transform place = spots.Find("Unit: Bass");
            sammie.transform.SetPositionAndRotation(place.position, place.rotation);
            Block(sammie.gameObject);
            var spot = VenueSetup.Spot<SammieSpot>(spots, "Sammie at the unit", place.position + Vector3.up * 1.05f, new Vector3(0.9f, 2.1f, 0.9f));
            spot.prompt = "talk to Sammie Rockbottom";
            spot.body = sammie;
            spot.atUnit = true;
        }

        // Everybody you can ask to join (Bandmate.CanJoin), where they'd be in Sledge's unit. Both singers have the same
        // place, because only one of them is in the band. Who's there and when is in Days/Routines.
        public static void PutRecruits(Transform street, Transform spots)
        {
            var kit = street.root.GetComponentInChildren<Drummer>();
            WindmillBody vargoth = CharacterFactory.Vargoth();
            vargoth.transform.SetParent(kit.transform, false);
            kit.body = vargoth;
            kit.Pose(0f, 0f);
            Transform stool = spots.Find("Unit: Drums");
            // The kit is in between, so the box comes out in front of it.
            Recruit("vargoth", vargoth, stool.position + stool.forward * 0.55f + Vector3.up * 0.95f, new Vector3(1.5f, 1.8f, 1.5f)).seat = kit;

            Transform place = spots.Find("Unit: Singer");
            foreach ((string id, WindmillBody singer) in new[] { ("leo", CharacterFactory.LeoPitt()), ("lizzy", CharacterFactory.LizzySparks()) })
            {
                singer.transform.SetParent(street, false);
                singer.transform.SetPositionAndRotation(place.position, place.rotation);
                Recruit(id, singer, place.position + Vector3.up * 1.05f, new Vector3(0.8f, 2.1f, 0.8f));
            }

            BandmateSpot Recruit(string id, WindmillBody body, Vector3 middle, Vector3 size)
            {
                Block(body.gameObject);
                var spot = VenueSetup.Spot<BandmateSpot>(spots, "Bandmate: " + id, middle, size);
                spot.id = id;
                spot.body = body;
                spot.prompt = "talk to " + Bandmate.Find(id).fullName;
                return spot;
            }
        }

        // Outside Animal Kingdom, with a cigarette. What he looks like the rest of the time is in the flat and on the kit.
        public static void PutVargothAtWork(Transform city, Transform spots)
        {
            Transform place = spots.Find(AnimalKingdom.Break);
            WindmillBody vargoth = CharacterFactory.VargothAtWork();
            vargoth.transform.SetParent(city, false);
            Lounger lounger = Lounger.LeanOnWall(vargoth, place);
            Block(vargoth.gameObject);
            var spot = VenueSetup.Spot<SmokeBreak>(spots, "Vargoth at work", place.position + place.forward * 0.1f + Vector3.up * 1.15f, new Vector3(0.9f, 2.3f, 0.9f));
            spot.body = vargoth;
            spot.lounger = lounger;
            spot.prompt = "talk to " + Bandmate.Find("vargoth").fullName;

            var cigarette = new GameObject("Cigarette", typeof(MeshFilter), typeof(MeshRenderer));
            cigarette.GetComponent<MeshFilter>().sharedMesh = PracticeRoomMeshes.Turned(new[]
            {
                new Vector2(0f, 0f), new Vector2(0.010f, 0f), new Vector2(0.010f, 0.15f), new Vector2(0f, 0.15f),
            }, 8, 0f, 871);
            cigarette.GetComponent<MeshRenderer>().sharedMaterial = CharacterFactory.Plain("Crowd Cigarette", new Color(0.92f, 0.88f, 0.80f), 0f, 0.1f);
            cigarette.transform.SetParent(vargoth.transform, false);
            spot.cigarette = cigarette.transform;
            GameObject ember = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ember.name = "Ember";
            Object.DestroyImmediate(ember.GetComponent<Collider>());
            ember.GetComponent<MeshRenderer>().sharedMaterial = CharacterFactory.Glowing("Ember", new Color(0.9f, 0.3f, 0.05f), new Color(1f, 0.28f, 0.03f));
            ember.transform.SetParent(cigarette.transform, false);
            ember.transform.localPosition = Vector3.up * 0.15f;
            ember.transform.localScale = new Vector3(0.022f, 0.02f, 0.022f);

            spot.smoke = WindmillSceneSetup.BuildSmoke(spot.transform, Vector3.zero, CharacterFactory.Glow("Smoke", "Assets/Stage/SmokePuff.png", false));
            ParticleSystem.MainModule main = spot.smoke.main; // a mouthful of it
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.35f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.16f, 0.38f);
            main.startColor = new Color(0.55f, 0.55f, 0.6f, 0.4f);
            main.maxParticles = 30;
            spot.Hold(0f);
        }

        // place: where his feet are, with his back to the wall.
        public static void PutTodd(Transform place, Transform spots, Transform among) => Buyer(spots, "todd", place, false, new Vector3(0.9f, 2.2f, 1.0f), among);

        // Two on a bench and one against a tree. Who's there when is in Days/Routines.
        public static void PutInPark(Transform park, Transform spots)
        {
            Buyer(spots, "doreen", OnBench("Doreen's bench", 10), true, new Vector3(0.9f, 1.5f, 1.0f), park);
            Buyer(spots, "marv", OnBench("Marv's bench", 7), true, new Vector3(0.9f, 1.5f, 1.0f), park);
            Buyer(spots, "hank", spots.Find("Hacky Tree"), false, new Vector3(1.0f, 2.2f, 1.0f), park);

            Transform OnBench(string name, int bench)
            {
                Transform place = spots.Find("Bench " + bench);
                return Group(name, spots, place.position + Vector3.up * BenchTop, place.eulerAngles.y);
            }
        }

        const float BenchTop = 0.47f;

        // place: the top of the seat, or their feet.
        static BuyerSpot Buyer(Transform spots, string id, Transform place, bool sits, Vector3 size, Transform street)
        {
            Vector3 middle = place.position + place.forward * 0.1f;
            float floor = place.position.y - (sits ? BenchTop : 0f);
            middle.y = floor + size.y / 2f;
            var spot = VenueSetup.Spot<BuyerSpot>(spots, "Buyer: " + id, middle, size);
            spot.customer = id;
            spot.place = place;
            spot.sits = sits;
            spot.floor = floor;
            spot.among = street;
            return spot;
        }

        // So you don't walk through them.
        static void Block(GameObject person)
        {
            var block = person.AddComponent<CapsuleCollider>();
            block.radius = 0.24f;
            block.height = 1.8f;
            block.center = new Vector3(0f, 0.9f, 0f);
        }
    }
}
