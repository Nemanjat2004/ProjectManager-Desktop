using System;
using System.Net.Http;
using System.Windows;

namespace ProjektiDesktop
{
    public partial class MainWindow : Window
    {
        // Kreiramo alat za slanje HTTP zahteva (kao Postman u kodu)
        private static readonly HttpClient klijent = new HttpClient();

        public MainWindow()
        {
            InitializeComponent();
        }

        // Ova funkcija se okida kada klikneš na dugme
        private async void DugmeTest_Click(object sender, RoutedEventArgs e)
        {
            TekstRezultat.Text = "Povezujem se sa serverom, sačekaj...";

            try
            {
                // OVDE STAVI TVOJ LARAGON LINK (zadrži /api/test-konekcije)
                string url = "http://projekat-api.test/api/test-konekcije";

                // Šaljemo GET zahtev na Laravel
                HttpResponseMessage odgovor = await klijent.GetAsync(url);

                if (odgovor.IsSuccessStatusCode)
                {
                    // Čitamo JSON koji je Laravel poslao
                    string jsonPodaci = await odgovor.Content.ReadAsStringAsync();

                    // Ispisujemo ga na ekran aplikacije
                    TekstRezultat.Text = "USPEŠNO!\n\nOdgovor servera:\n" + jsonPodaci;
                }
                else
                {
                    TekstRezultat.Text = "Greška: Server je vratio status " + odgovor.StatusCode;
                }
            }
            catch (Exception ex)
            {
                // Ako nesto pukne (npr. ugašen Laragon, pogrešan link)
                TekstRezultat.Text = "Greška pri konekciji:\n" + ex.Message;
            }
        }
    }
}