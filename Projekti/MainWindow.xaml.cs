using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;

namespace ProjektiDesktop
{
    public partial class MainWindow : Window
    {
        private static readonly HttpClient klijent = new HttpClient();

        public MainWindow()
        {
            InitializeComponent();

            // KLJUČNA ISPRAVKA: Kažemo Laravelu da UVEK očekujemo JSON nazad
            klijent.DefaultRequestHeaders.Accept.Clear();
            klijent.DefaultRequestHeaders.Accept.Add(new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));
        }

        private async void DugmeRadnik_Click(object sender, RoutedEventArgs e)
        {
            await PokusajLogovanje("radnik");
        }

        private async void DugmeAdmin_Click(object sender, RoutedEventArgs e)
        {
            await PokusajLogovanje("admin");
        }

        private async Task PokusajLogovanje(string uloga)
        {
            if (!ProveriUnos()) return;

            TekstGreska.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Colors.Gray);
            TekstGreska.Text = "Povezivanje sa serverom...";

            try
            {
                var podaci = new
                {
                    username = UnosUsername.Text,
                    password = UnosSifra.Password,
                    role = uloga
                };

                string jsonPodaci = JsonSerializer.Serialize(podaci);
                var sadrzaj = new StringContent(jsonPodaci, Encoding.UTF8, "application/json");

                string url = "http://projekat-api.test/api/login";
                HttpResponseMessage odgovor = await klijent.PostAsync(url, sadrzaj);
                string odgovorServera = await odgovor.Content.ReadAsStringAsync();

                if (odgovor.IsSuccessStatusCode)
                {
                    // 1. Vadimo token iz Laravelovog odgovora
                    using (JsonDocument doc = JsonDocument.Parse(odgovorServera))
                    {
                        string dobijeniToken = doc.RootElement.GetProperty("token").GetString();

                        // Opciono: Vadimo i ime korisnika da ga pozdravimo
                        string imeKorisnika = doc.RootElement.GetProperty("korisnik").GetProperty("name").GetString();

                        // 2. Čuvamo token u naš klijent (od sada pa nadalje, svaki zahtev ka Laravelu ide uz ovaj token)
                        klijent.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", dobijeniToken);

                        // 3. Otvaramo novi prozor (Dashboard)
                        DashboardWindow dashboard = new DashboardWindow();
                        dashboard.TekstDobrodoslice.Text = "Dobrodošli, " + imeKorisnika + "!";
                        dashboard.Show();

                        // 4. Gasimo ovaj prozor za logovanje
                        this.Close();
                    }
                }
                else
                {
                    // KLJUČNA ISPRAVKA: Bezbedno pokušavamo da parsiramo JSON
                    try
                    {
                        using (JsonDocument doc = JsonDocument.Parse(odgovorServera))
                        {
                            // Ako greška ima polje "poruka" (naša Laravel logika)
                            if (doc.RootElement.TryGetProperty("poruka", out JsonElement porukaElement))
                            {
                                TekstGreska.Text = porukaElement.GetString();
                            }
                            // Ako je Laravel vratio sistemsku grešku iz validacije (npr. 'message')
                            else if (doc.RootElement.TryGetProperty("message", out JsonElement messageElement))
                            {
                                TekstGreska.Text = messageElement.GetString();
                            }
                        }
                        TekstGreska.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Colors.Red);
                    }
                    catch
                    {
                        // Ako odgovor opet počne sa '<' (HTML kod fatalne greške na serveru)
                        TekstGreska.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Colors.Red);
                        TekstGreska.Text = $"Serverska greška ({odgovor.StatusCode}). Proverite Laravel bazu i logove.";
                    }
                }
            }
            catch (Exception ex)
            {
                TekstGreska.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Colors.Red);
                TekstGreska.Text = "Greška pri povezivanju: " + ex.Message;
            }
        }

        private bool ProveriUnos()
        {
            if (string.IsNullOrWhiteSpace(UnosUsername.Text) || string.IsNullOrWhiteSpace(UnosSifra.Password))
            {
                TekstGreska.Foreground = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Colors.Red);
                TekstGreska.Text = "Molimo vas unesite i korisničko ime i lozinku.";
                return false;
            }
            return true;
        }
    }
}