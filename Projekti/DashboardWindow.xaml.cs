using System;
using System.ComponentModel;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Linq;
using System.Threading.Tasks;

namespace ProjektiDesktop
{
    public partial class DashboardWindow : Window
    {

        private bool odjavaUToku = false;

        // DODAJ OVE DVE LINIJE:
        public static string TrenutniToken = "";
        public static string TrenutnoImeAdmina = "";

        private static readonly HttpClient klijent = new HttpClient();


        public DashboardWindow(string token, string imeAdmina)
        {
            InitializeComponent();
            TrenutniToken = token;
            TrenutnoImeAdmina = imeAdmina;
            klijent.DefaultRequestHeaders.Accept.Clear();
            klijent.DefaultRequestHeaders.Accept.Add(
                new System.Net.Http.Headers.MediaTypeWithQualityHeaderValue("application/json"));
            Loaded += DashboardWindow_Loaded;
        }

        private async void DashboardWindow_Loaded(object sender, RoutedEventArgs e)
        {
            // Prikazujemo ime admina na fiksiranoj kartici
            ZaposleniAdminIme.Text = TrenutnoImeAdmina;
            TekstImeKorisnika.Text = TrenutnoImeAdmina;

            try
            {
                
                klijent.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", TrenutniToken);

                string url = "http://projekat-api.test/api/moji-radnici";
                HttpResponseMessage odgovor = await klijent.GetAsync(url);

                if (odgovor.IsSuccessStatusCode)
                {
                    string jsonPodaci = await odgovor.Content.ReadAsStringAsync();

                    using (JsonDocument doc = JsonDocument.Parse(jsonPodaci))
                    {
                        // 1. Pretvaramo JSON u listu i SORTIRAMO (Logistika ide na vrh)
                        var sviZaposleni = doc.RootElement.EnumerateArray()
                            .OrderBy(radnik => radnik.GetProperty("role").GetString() == "logistika" ? 0 : 1)
                            .ToList();

                        foreach (JsonElement radnik in sviZaposleni)
                        {
                            string imeRadnika = radnik.GetProperty("name").GetString();
                            string ulogaRadnika = radnik.GetProperty("role").GetString();

                            // Dodajemo u desni mali panel (staro)
                            DodajRadnikaUDsnuTraku(imeRadnika);

                            // Dodajemo u veliku centralnu listu (novo)
                            DodajRadnikaUGlavnuListu(imeRadnika, ulogaRadnika);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Greška: " + ex.Message);
            }
        }

        // --- NOVO: Navigacija menija ---
        private void DugmePocetna_Click(object sender, RoutedEventArgs e)
        {
            PanelPocetna.Visibility = Visibility.Visible;
            PanelZaposleni.Visibility = Visibility.Collapsed;
            PanelProjekti.Visibility = Visibility.Collapsed;
        }

        private void DugmeZaposleni_Click(object sender, RoutedEventArgs e)
        {
            PanelPocetna.Visibility = Visibility.Collapsed;
            PanelZaposleni.Visibility = Visibility.Visible;
            PanelProjekti.Visibility = Visibility.Collapsed;
        }

        // --- NOVO: Crtanje velike kartice za radnika sa menijem ---
        private void DodajRadnikaUGlavnuListu(string ime, string uloga)
        {
            // 1. Pravimo karticu (Border)
            Border kartica = new Border
            {
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#060C19")),
                BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E283D")),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(5),
                Margin = new Thickness(0, 0, 0, 15),
                Padding = new Thickness(15),
                Cursor = System.Windows.Input.Cursors.Hand // Prstić kada pređeš mišem
            };

            // 2. Pravimo vizuelni deo (Ime i Uloga)
            StackPanel sadrzaj = new StackPanel { Orientation = Orientation.Horizontal };
            Ellipse krug = new Ellipse { Width = 40, Height = 40, Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(uloga == "logistika" ? "#005A82" : "#333333")) };

            StackPanel tekstovi = new StackPanel { Margin = new Thickness(15, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            TextBlock txtIme = new TextBlock { Text = ime, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F0E6D2")), FontSize = 16, FontWeight = FontWeights.Bold };
            TextBlock txtUloga = new TextBlock { Text = uloga.ToUpper(), Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(uloga == "logistika" ? "#00D26A" : "#A09B8C")), FontSize = 12 };

            tekstovi.Children.Add(txtIme);
            tekstovi.Children.Add(txtUloga);
            sadrzaj.Children.Add(krug);
            sadrzaj.Children.Add(tekstovi);
            kartica.Child = sadrzaj;

            // 3. Pravimo PADAJUĆI MENI (ContextMenu)
            ContextMenu meni = new ContextMenu();
            MenuItem opcijaPoruka = new MenuItem { Header = "💬 Pošalji poruku" };
            MenuItem opcijaUloga = new MenuItem { Header = "⚙️ Promeni ulogu (Projekti)" };
            MenuItem opcijaObrisi = new MenuItem { Header = "🗑️ Obriši radnika", Foreground = Brushes.Red };

            // Šta se dešava kada se klikne na "Promeni ulogu"
            opcijaUloga.Click += (sender, e) =>
            {
                OtvoriModalUloga(ime);
            };

            meni.Items.Add(opcijaPoruka);
            meni.Items.Add(opcijaUloga);
            meni.Items.Add(new Separator()); // Linija razdvajanja
            meni.Items.Add(opcijaObrisi);

            kartica.ContextMenu = meni;

            // Prikazujemo meni kada se klikne levi klik na karticu
            kartica.MouseLeftButtonUp += (sender, e) => { kartica.ContextMenu.IsOpen = true; };

            // 4. Ubacujemo karticu na ekran
            GlavnaListaRadnikaSadrzaj.Children.Add(kartica);
        }
        // --- LOGIKA ZA MODAL ULOGA ---

        private void OtvoriModalUloga(string ime)
        {
            TxtNaslovModalaUloga.Text = "PROMENI ULOGU: " + ime.ToUpper();
            ModalPromeniUlogu.Visibility = Visibility.Visible;
        }

        private void DugmeZatvoriModalUloga_Click(object sender, RoutedEventArgs e)
        {
            ModalPromeniUlogu.Visibility = Visibility.Collapsed;
        }

        private void DugmeSacuvajUlogu_Click(object sender, RoutedEventArgs e)
        {
            if (ComboProjekti.SelectedItem == null || ComboUloge.SelectedItem == null)
            {
                MessageBox.Show("Molimo izaberite projekat i ulogu.");
                return;
            }
            string izabraniProjekat = (ComboProjekti.SelectedItem as ComboBoxItem).Content.ToString();
            string izabranaUloga = (ComboUloge.SelectedItem as ComboBoxItem).Content.ToString();

            // Za sada samo ispisujemo, kasnije ćemo ovde dodati API poziv ka Laravelu
            MessageBox.Show($"Uspešno sačuvano!\nProjekat: {izabraniProjekat}\nUloga: {izabranaUloga}", "Sistem ažuriran");

            ModalPromeniUlogu.Visibility = Visibility.Collapsed;
        }


        // --- STARA: Funkcija za desnu traku (Samo preimenovana da izbegnemo duplikate) ---
        private void DodajRadnikaUDsnuTraku(string ime)
        {
            Grid red = new Grid { Margin = new Thickness(0, 0, 0, 15), Cursor = System.Windows.Input.Cursors.Hand };
            red.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
            red.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Ellipse krug = new Ellipse { Width = 32, Height = 32, HorizontalAlignment = HorizontalAlignment.Left };
            krug.Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D4AF37"));
            red.Children.Add(krug);

            StackPanel info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(info, 1);

            TextBlock txtIme = new TextBlock { Text = ime, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F0E6D2")), FontWeight = FontWeights.Bold, FontSize = 14 };
            TextBlock txtStatus = new TextBlock { Text = "🟢 Online", Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#00D26A")), FontSize = 11 };

            info.Children.Add(txtIme);
            info.Children.Add(txtStatus);
            red.Children.Add(info);

            // --- DODAVANJE ISTOG MENIJA ---
            ContextMenu meni = new ContextMenu();
            MenuItem opcijaPoruka = new MenuItem { Header = "💬 Pošalji poruku" };
            MenuItem opcijaUloga = new MenuItem { Header = "⚙️ Promeni ulogu (Projekti)" };
            MenuItem opcijaObrisi = new MenuItem { Header = "🗑️ Obriši radnika", Foreground = Brushes.Red };

            opcijaUloga.Click += (s, e) => OtvoriModalUloga(ime); // Poziva funkciju koju ćemo sad napraviti

            meni.Items.Add(opcijaPoruka);
            meni.Items.Add(opcijaUloga);
            meni.Items.Add(new Separator());
            meni.Items.Add(opcijaObrisi);

            red.ContextMenu = meni;
            red.MouseLeftButtonUp += (s, e) => { red.ContextMenu.IsOpen = true; };

            SpisakRadnikaSadrzaj.Children.Add(red);
        }

        // --- STARE FUNKCIJE ZA DUGMIĆE (Nepromenjene) ---
        private void DugmeSakrijRadnike_Click(object sender, RoutedEventArgs e)
        {
            if (PanelListaRadnika.Visibility == Visibility.Visible)
                PanelListaRadnika.Visibility = Visibility.Collapsed;
            else
                PanelListaRadnika.Visibility = Visibility.Visible;
        }

        private void DugmeOdjava_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxResult odgovor = MessageBox.Show("Da li ste sigurni da želite da se odjavite?", "Odjava", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (odgovor == MessageBoxResult.Yes)
            {
                odjavaUToku = true;
                MainWindow loginProzor = new MainWindow();
                loginProzor.Show();
                this.Close();
            }
        }

        private void Window_Closing(object sender, CancelEventArgs e)
        {
            if (odjavaUToku) return;
            MessageBoxResult odgovor = MessageBox.Show("Da li ste sigurni da želite da izađete iz aplikacije?", "Gašenje", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (odgovor == MessageBoxResult.No) e.Cancel = true;
        }

        // --- LOGIKA ZA DODAVANJE RADNIKA ---

        private void DugmeOtvoriModalRadnik_Click(object sender, RoutedEventArgs e)
        {
            ModalDodajRadnika.Visibility = Visibility.Visible;
        }

        private void DugmeZatvoriModalRadnik_Click(object sender, RoutedEventArgs e)
        {
            ModalDodajRadnika.Visibility = Visibility.Collapsed;
        }

        private async void DugmeSacuvajRadnika_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(UnosNoviIme.Text) || string.IsNullOrWhiteSpace(UnosNoviUsername.Text) ||
                string.IsNullOrWhiteSpace(UnosNoviEmail.Text) || string.IsNullOrWhiteSpace(UnosNoviSifra.Password))
            {
                MessageBox.Show("Molimo vas popunite sva polja.", "Upozorenje", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                var podaci = new
                {
                    name = UnosNoviIme.Text,
                    username = UnosNoviUsername.Text,
                    email = UnosNoviEmail.Text,
                    password = UnosNoviSifra.Password
                };

                string jsonPodaci = JsonSerializer.Serialize(podaci);
                var sadrzaj = new StringContent(jsonPodaci, System.Text.Encoding.UTF8, "application/json");

                
                klijent.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", TrenutniToken);
                
                string url = "http://projekat-api.test/api/dodaj-radnika";
                HttpResponseMessage odgovor = await klijent.PostAsync(url, sadrzaj);
                string odgovorServera = await odgovor.Content.ReadAsStringAsync();

                if (odgovor.IsSuccessStatusCode)
                {
                    MessageBox.Show("Radnik je uspešno dodat!", "Uspeh", MessageBoxButton.OK, MessageBoxImage.Information);

                    // Očisti polja, zatvori modal i dodaj ga vizuelno na listu bez restarta
                    UnosNoviIme.Clear();
                    UnosNoviUsername.Clear();
                    UnosNoviEmail.Clear();
                    UnosNoviSifra.Clear();
                    ModalDodajRadnika.Visibility = Visibility.Collapsed;

                    // 1. Dodajemo ga u malu desnu traku (ovde mu uvek stavljamo zlatnu boju kao i ostalima)
                    DodajRadnikaUDsnuTraku(podaci.name);

                    // 2. Dodajemo ga u veliku centralnu listu zaposlenih (ovde mu definišemo ulogu 'radnik')
                    DodajRadnikaUGlavnuListu(podaci.name, "radnik");
                }
                else
                {
                    // Ispisujemo Laravel grešku (npr. Zauzeto ime, ili Limit radnika probijen)
                    using (JsonDocument doc = JsonDocument.Parse(odgovorServera))
                    {
                        if (doc.RootElement.TryGetProperty("poruka", out JsonElement poruka))
                            MessageBox.Show(poruka.GetString(), "Greška", MessageBoxButton.OK, MessageBoxImage.Error);
                        else if (doc.RootElement.TryGetProperty("message", out JsonElement message))
                            MessageBox.Show(message.GetString(), "Greška pri unosu", MessageBoxButton.OK, MessageBoxImage.Error);
                        else
                            MessageBox.Show("Došlo je do sistemske greške.", "Greška", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Greška pri povezivanju: " + ex.Message, "Greška", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        private async void DugmeProjekti_Click(object sender, RoutedEventArgs e)
        {
            PanelPocetna.Visibility = Visibility.Collapsed;
            PanelZaposleni.Visibility = Visibility.Collapsed;
            PanelProjekti.Visibility = Visibility.Visible;

            if (GlavnaListaProjekataWrap.Children.Count == 0)
                await UcitajProjekteIzBaze();
        }

        private async Task UcitajProjekteIzBaze()
        {
            try
            {
                string url = "http://projekat-api.test/api/moji-projekti";
                HttpResponseMessage odgovor = await klijent.GetAsync(url);

                if (!odgovor.IsSuccessStatusCode)
                {
                    MessageBox.Show("Greška pri učitavanju projekata.", "Greška", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                string json = await odgovor.Content.ReadAsStringAsync();

                using (JsonDocument doc = JsonDocument.Parse(json))
                {
                    foreach (JsonElement p in doc.RootElement.EnumerateArray())
                    {
                        string naziv = p.GetProperty("naziv").GetString();
                        string opis = p.GetProperty("opis").GetString() ?? "";
                        string status = p.GetProperty("status").GetString();
                        int radnika = p.GetProperty("radnici_count").GetInt32();

                        // Datum
                        string datumTekst = "";
                        if (p.TryGetProperty("created_at", out JsonElement created))
                            datumTekst = "Početak: " + DateTime.Parse(created.GetString()).ToString("d. MMM yyyy");

                        // Boja po statusu
                        string bojaPocetna, bojaKraj;
                        if (status == "aktivan") { bojaPocetna = "#1d4ed8"; bojaKraj = "#0f172a"; }
                        else if (status == "u_planu") { bojaPocetna = "#b45309"; bojaKraj = "#1c1917"; }
                        else { bojaPocetna = "#be123c"; bojaKraj = "#1e1b2e"; }

                        DodajKarticuProjekta(naziv, opis, status, radnika, 0, datumTekst, "", bojaPocetna, bojaKraj);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Greška: " + ex.Message, "Greška", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void DodajKarticuProjekta(string naziv, string opis, string status, int radnika, int online, string datumPocetak, string datumKraj, string bojaPocetna, string bojaKraj)
        {
            Border kartica = new Border
            {
                Width = 340,
                MinHeight = 190,
                CornerRadius = new CornerRadius(12),
                Margin = new Thickness(0, 0, 16, 16),
                Padding = new Thickness(18),
                Cursor = System.Windows.Input.Cursors.Hand,
                BorderThickness = new Thickness(1),
                BorderBrush = new SolidColorBrush(Color.FromArgb(50, 255, 255, 255)),
            };

            var gradient = new LinearGradientBrush
            {
                StartPoint = new System.Windows.Point(0, 0),
                EndPoint = new System.Windows.Point(1, 1)
            };
            gradient.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(bojaPocetna), 0));
            gradient.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(bojaKraj), 1));
            kartica.Background = gradient;

            StackPanel glavni = new StackPanel();

            string datumTekst = datumPocetak;
            if (!string.IsNullOrEmpty(datumKraj)) datumTekst += "\nKraj: " + datumKraj;
            glavni.Children.Add(new TextBlock
            {
                Text = datumTekst,
                FontSize = 11,
                TextAlignment = TextAlignment.Right,
                Margin = new Thickness(0, 0, 0, 8),
                Foreground = new SolidColorBrush(Color.FromArgb(160, 255, 255, 255))
            });

            WrapPanel naslovRed = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
            naslovRed.Children.Add(new TextBlock
            {
                Text = naziv,
                Foreground = Brushes.White,
                FontSize = 18,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            naslovRed.Children.Add(new TextBlock
            {
                Text = $"👤 {radnika} radnika",
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromArgb(160, 255, 255, 255)),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 0)
            });
            glavni.Children.Add(naslovRed);

            glavni.Children.Add(new TextBlock
            {
                Text = opis,
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 18,
                Margin = new Thickness(0, 0, 0, 14),
                Foreground = new SolidColorBrush(Color.FromArgb(160, 255, 255, 255))
            });

            Color bojaLampice;
            string onlineTekst = "";
            if (status == "aktivan") { bojaLampice = (Color)ColorConverter.ConvertFromString("#22c55e"); onlineTekst = $"{online} online"; }
            else if (status == "u_planu") { bojaLampice = (Color)ColorConverter.ConvertFromString("#eab308"); }
            else { bojaLampice = (Color)ColorConverter.ConvertFromString("#ef4444"); }

            StackPanel dno = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            if (!string.IsNullOrEmpty(onlineTekst))
                dno.Children.Add(new TextBlock
                {
                    Text = onlineTekst,
                    FontSize = 12,
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 8, 0),
                    Foreground = new SolidColorBrush(Color.FromArgb(160, 255, 255, 255))
                });
            dno.Children.Add(new Ellipse { Width = 14, Height = 14, Fill = new SolidColorBrush(bojaLampice), VerticalAlignment = VerticalAlignment.Center });
            glavni.Children.Add(dno);

            kartica.Child = glavni;
            GlavnaListaProjekataWrap.Children.Add(kartica);
        }
    }
}