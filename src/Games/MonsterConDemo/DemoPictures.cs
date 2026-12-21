using System.Collections.Generic;
using BeautifulGlitch;
using HarmonyLib;

namespace MonsterConAccessibilityMod
{
    // Halfway through, the demo shows a slideshow of what the full game has. The narrator's lines
    // only make sense with the pictures ("A shop full of mystery boxes..."), so each picture is
    // described after its line, once.
    internal static class DemoPictures
    {
        private const string Prefix = "background_demo_";

        private static readonly Dictionary<string, string> Descriptions = new Dictionary<string, string>
        {
            { "01", "The Green player and Omen, drawn small and cute, share a sofa and a blanket in front of a computer." },
            { "02", "April and the Blue player sit on a balcony at sunset under fairy lights. April laughs through tears; the Blue player hugs their knees, looking worried." },
            { "03", "The Friend-O-Mat, a vending machine for calling friends, with a bird saying \"Call a friend!\" It offers Vera, Scott, Miranda, Sawyer, Gerard and Kale. The other slots are locked." },
            { "04", "The Yellow player sits alone on the same balcony, thinking." },
            { "05", "A screen titled \"Who will you be your con love?\" shows Doug, Omen, Zoe, Liam, April and Nico. The chosen button is the Red player alone: \"None of them\"." },
            { "06", "The Red player and Nico grin, cheek to cheek, surrounded by hearts." },
            { "07", "The Red player cries and drops a rose while Nico laughs from inside a treasure chest full of teeth." },
            { "08", "Zoe poses in a tiger-striped bikini, with cat ears and a tail, among huge orange cat cushions." },
            { "09", "Six new monsters: a colourful one covered in paper tags, a muscular beetle with a sign saying \"Free hugs\", a hooded one in a chair with skeletal arms, a many-armed crafter in an apron, a giant worm in a suit, and a dark figure with antennae." },
            { "10", "A smiling white fox with many tails runs a shop counter with four boxes. The chosen one is \"Zodiac Thirst: Cosmic Office\". Its text says it has 6 of the 12 star signs, as figurines with effects on people's stats." },
            { "11", "The box is open. \"This item is for Red\": a figurine of Libra, head of Client Relations. Effect: average all your stats." },
            { "12", "A comic cover, \"Punching Harder\": Damien in a metal glove, with a ponytailed fighter and an old tiger master behind." },
            { "13", "A question, \"If you were in a band, what would you name it?\" The answers are \"Twin Dolphins of Fire\", \"Surgical Eye Removal\", \"Kawaii Eyes Forever\" and \"Anal Beads Sexy Deadly Whiplash\". \"Surgical Eye Removal\" is chosen." },
            { "14", "Three comic panels. Damien faces Aaravi at a tournament final and says: \"Looks like today you'll get a taste of my secret technique: surgical eye removal!\" Then someone takes a punch to the face. The answer chosen before has become the technique's name." },
            { "15", "Two pictures: a green monster in a train driver's cap hugging toy trains, and a student whose head is a ball of lightning." },
            { "16", "A comic cover, \"Trenchcoat Panic!\", marked 18+: a mummy and a werewolf in trench coats squeeze a startled blue monster between them." },
            { "17", "A demon with antlers falls over screaming while a blue wolf with a red mohawk clings to one leg." },
            { "18", "April peeks out from a storm drain in the street." },
        };

        private static string _last;

        // For the i key: the slideshow picture with this name, or empty.
        internal static string Named(string name)
        {
            string text;
            return name.StartsWith(Prefix) && Descriptions.TryGetValue(name.Substring(Prefix.Length), out text) ? text : string.Empty;
        }

        internal static string Describe(EventScene scene)
        {
            string id = null;
            if (scene != null && scene.illustrations.Count > 0)
            {
                List<string> names = Traverse.Create(scene.illustrations[0]).Field("assetNames").GetValue<List<string>>();
                id = names == null || names.Count == 0 ? null : names[0];
            }

            bool changed = id != _last;
            _last = id;

            string text;
            return changed && id != null && id.StartsWith(Prefix)
                && Descriptions.TryGetValue(id.Substring(Prefix.Length), out text)
                ? "Picture: " + text
                : string.Empty;
        }
    }
}
