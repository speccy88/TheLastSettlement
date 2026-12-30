using TheLastSettlement.Rendu;

static partial class Tests
{
    // Le dessin de l'accueil est indépendant de Triforge et de tout profil de jeu.
    static void ExportIdentity(string folder)
    {
        Directory.CreateDirectory(folder);
        void Write(string name, Toile image)
        {
            using var f = File.Create(Path.Combine(folder, name + ".ppm"));
            f.Write(System.Text.Encoding.ASCII.GetBytes($"P6\n{image.W} {image.H}\n255\n"));
            foreach (uint pixel in image.Data)
            {
                f.WriteByte((byte)Toile.R(pixel));
                f.WriteByte((byte)Toile.G(pixel));
                f.WriteByte((byte)Toile.B(pixel));
            }
        }
        Write("icon", Frontispice.Icon());
        Write("banner", Frontispice.Val(420, 120, true));
        Write("titre", Frontispice.Val(427, 240));
    }
}
