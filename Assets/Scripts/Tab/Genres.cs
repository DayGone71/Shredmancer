namespace Shredmancer.Tab
{
    // The genres a riff can have, from the genre paths in the Master Reference (section 6).
    // Riffs store the name as text, so new genres can be added here without breaking old files.
    // Anything that suits itself to a song (stage lights, crowds) can compare Riff.genre to these.
    public static class Genres
    {
        public const string None = "";

        public const string Heavy = "Heavy Metal";
        public const string Thrash = "Thrash Metal";
        public const string Black = "Black Metal";
        public const string Death = "Death Metal";
        public const string Doom = "Doom Metal";
        public const string Drone = "Drone";
        public const string Stoner = "Stoner Metal";
        public const string Prog = "Prog Metal";
        public const string Post = "Post-Metal";
        public const string Power = "Power Metal";
        public const string Symphonic = "Symphonic Metal";
        public const string Folk = "Folk Metal";
        public const string Christian = "Christian Metal";
        public const string Glam = "Glam Metal";
        public const string Nu = "Nu-Metal";

        public static readonly string[] All =
        {
            Heavy, Thrash, Black, Death, Doom, Drone, Stoner, Prog, Post,
            Power, Symphonic, Folk, Christian, Glam, Nu
        };
    }
}
