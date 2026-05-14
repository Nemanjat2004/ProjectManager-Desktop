using System;
using System.ComponentModel;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ProjektiDesktop
{
    public partial class DashboardWindow : Window
    {
        private bool odjavaUToku = false;

        public static string TrenutniToken = "";
        public static string TrenutnoImeAdmina = "";

        private static readonly HttpClient klijent = new HttpClient();

        private int trenutniRadnikId = 0;
        private int izabraniProjekatId = 0;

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
            ZaposleniAdminIme.Text = TrenutnoImeAdmina;
            TekstImeKorisnika.Text = TrenutnoImeAdmina;

            klijent.DefaultRequestHeaders.Authorization =
                new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", TrenutniToken);

            await UcitajRadnikeIzBaze();
        }

        // Pomoćna funkcija za kreiranje "Nemanja T."
        private string SkratiIme(string punoIme)
        {
            if (string.IsNullOrWhiteSpace(punoIme)) return "";
            var delovi = punoIme.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (delovi.Length >= 2) return $"{delovi[0]} {delovi[1][0]}.";
            return delovi[0];
        }

        private async Task UcitajRadnikeIzBaze()
        {
            GlavnaListaRadnikaSadrzaj.Children.Clear();
            SpisakRadnikaSadrzaj.Children.Clear();
            SpisakRadnikaSadrzaj.Children.Add(new TextBlock { Text = "TIM (AKTIVNOSTI)", Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D4AF37")), FontSize = 12, FontWeight = FontWeights.Bold, Margin = new Thickness(5, 0, 0, 15) });

            try
            {
                var odgovor = await klijent.GetAsync("http://projekat-api.test/api/moji-radnici");
                if (odgovor.IsSuccessStatusCode)
                {
                    string jsonPodaci = await odgovor.Content.ReadAsStringAsync();
                    using (JsonDocument doc = JsonDocument.Parse(jsonPodaci))
                    {
                        var sviZaposleni = doc.RootElement.EnumerateArray()
                            .OrderBy(r => r.GetProperty("role").GetString() == "logistika" ? 0 : 1)
                            .ToList();

                        foreach (JsonElement radnik in sviZaposleni)
                        {
                            string imeRadnika = radnik.GetProperty("name").GetString();
                            string ulogaRadnika = radnik.GetProperty("role").GetString();
                            int idRadnika = radnik.GetProperty("id").GetInt32();

                            List<string> projektiRadnika = new List<string>();
                            if (radnik.TryGetProperty("projekti", out JsonElement projektiJson))
                            {
                                foreach (JsonElement p in projektiJson.EnumerateArray())
                                    projektiRadnika.Add(p.GetProperty("naziv").GetString());
                            }

                            Random rnd = new Random();
                            int randomSati = rnd.Next(10, 160);

                            DodajRadnikaUDsnuTraku(imeRadnika, idRadnika, ulogaRadnika);
                            DodajRadnikaUGlavnuListu(imeRadnika, ulogaRadnika, idRadnika, projektiRadnika, randomSati);
                        }
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("Greška pri učitavanju radnika: " + ex.Message); }
        }

        // ===================== NAVIGACIJA =====================

        private void PrikaziPanel(FrameworkElement panel)
        {
            PanelPocetna.Visibility = Visibility.Collapsed;
            PanelZaposleni.Visibility = Visibility.Collapsed;
            PanelProjekti.Visibility = Visibility.Collapsed;
            PanelDetaljiProjekta.Visibility = Visibility.Collapsed;
            PanelDetaljiRadnika.Visibility = Visibility.Collapsed;

            panel.Visibility = Visibility.Visible;
        }

        private void DugmePocetna_Click(object sender, RoutedEventArgs e) => PrikaziPanel(PanelPocetna);
        private void DugmeZaposleni_Click(object sender, RoutedEventArgs e) => PrikaziPanel(PanelZaposleni);

        private async void DugmeProjekti_Click(object sender, RoutedEventArgs e)
        {
            PrikaziPanel(PanelProjekti);
            GlavnaListaProjekataWrap.Children.Clear();
            await UcitajProjekteIzBaze();
        }

        // ===================== DESNA TRAKA SA MENIJEM =====================

        private void DodajRadnikaUDsnuTraku(string ime, int id, string uloga)
        {
            Border kontejner = new Border { Style = (Style)FindResource("SidebarRadnikItem") };

            Grid red = new Grid();
            red.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
            red.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Ellipse krug = new Ellipse { Width = 32, Height = 32, HorizontalAlignment = HorizontalAlignment.Left, Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(uloga == "logistika" ? "#005A82" : "#D4AF37")) };
            Grid.SetColumn(krug, 0);
            red.Children.Add(krug);

            StackPanel info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(info, 1);
            info.Children.Add(new TextBlock { Text = ime, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F0E6D2")), FontWeight = FontWeights.Bold, FontSize = 13 });
            info.Children.Add(new TextBlock { Text = "🟢 Online", Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#00D26A")), FontSize = 11 });
            red.Children.Add(info);

            kontejner.Child = red;

            // OVO rešava problem otvaranja menija u desnoj traci!
            kontejner.MouseLeftButtonUp += (s, ev) =>
            {
                kontejner.ContextMenu = NapraviMeniZaRadnika(ime, id, uloga);
                kontejner.ContextMenu.IsOpen = true;
            };

            SpisakRadnikaSadrzaj.Children.Add(kontejner);
        }

        // ===================== GLAVNA LISTA ZAPOSLENIH (SPA) =====================

        private void DodajRadnikaUGlavnuListu(string ime, string uloga, int id, List<string> projekti, int odradjeniSati = 0)
        {
            Border kartica = new Border { Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#060C19")), BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E283D")), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Margin = new Thickness(0, 0, 0, 15), Padding = new Thickness(20), Cursor = System.Windows.Input.Cursors.Hand };

            Grid glavniGrid = new Grid();
            glavniGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(65) });
            glavniGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            glavniGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Ellipse krug = new Ellipse { Width = 45, Height = 45, Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString(uloga == "logistika" ? "#005A82" : "#333333")), VerticalAlignment = VerticalAlignment.Top };
            Grid.SetColumn(krug, 0); glavniGrid.Children.Add(krug);

            StackPanel infoPanel = new StackPanel { VerticalAlignment = VerticalAlignment.Top };
            Grid.SetColumn(infoPanel, 1);
            infoPanel.Children.Add(new TextBlock { Text = ime, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F0E6D2")), FontSize = 18, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 0, 4) });
            infoPanel.Children.Add(new TextBlock { Text = uloga.ToUpper(), Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(uloga == "logistika" ? "#00D26A" : "#A09B8C")), FontSize = 12, Margin = new Thickness(0, 0, 0, 12) });

            WrapPanel projektiPanel = new WrapPanel { Orientation = Orientation.Horizontal };
            if (projekti != null && projekti.Count > 0)
            {
                foreach (string pNaziv in projekti)
                {
                    Border tag = new Border { Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E283D")), CornerRadius = new CornerRadius(4), Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(0, 0, 8, 8) };
                    tag.Child = new TextBlock { Text = pNaziv, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D4AF37")), FontSize = 11, FontWeight = FontWeights.SemiBold };
                    projektiPanel.Children.Add(tag);
                }
            }
            else projektiPanel.Children.Add(new TextBlock { Text = "Trenutno nema dodeljenih projekata.", Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#666666")), FontSize = 12, FontStyle = FontStyles.Italic });

            infoPanel.Children.Add(projektiPanel); glavniGrid.Children.Add(infoPanel);

            StackPanel desniPanel = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top };
            Grid.SetColumn(desniPanel, 2);
            StackPanel statusPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 0, 15) };
            statusPanel.Children.Add(new TextBlock { Text = "Aktivan na radu", Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#00D26A")), FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
            statusPanel.Children.Add(new Ellipse { Width = 12, Height = 12, Fill = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#00D26A")), VerticalAlignment = VerticalAlignment.Center });
            desniPanel.Children.Add(statusPanel);
            desniPanel.Children.Add(new TextBlock { Text = $"{odradjeniSati}h", Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F0E6D2")), FontSize = 22, FontWeight = FontWeights.ExtraBold, HorizontalAlignment = HorizontalAlignment.Right });
            desniPanel.Children.Add(new TextBlock { Text = "odrađeno ovog meseca", Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#A09B8C")), FontSize = 11, HorizontalAlignment = HorizontalAlignment.Right });

            glavniGrid.Children.Add(desniPanel); kartica.Child = glavniGrid;

            // Klik na glavnu karticu otvara detalje radnika
            kartica.MouseLeftButtonUp += (s, ev) =>
            {
                PrikazImeDetaljiRadnika.Text = ime;
                PrikazUlogaDetaljiRadnika.Text = uloga.ToUpper();
                TabelaProjekataRadnika.Children.Clear();

                if (projekti != null && projekti.Count > 0)
                {
                    foreach (string pNaziv in projekti)
                    {
                        Border tag = new Border { Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E283D")), CornerRadius = new CornerRadius(4), Padding = new Thickness(15, 10, 15, 10), Margin = new Thickness(0, 0, 0, 10) };
                        tag.Child = new TextBlock { Text = pNaziv, Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D4AF37")), FontSize = 14, FontWeight = FontWeights.Bold };
                        TabelaProjekataRadnika.Children.Add(tag);
                    }
                }
                else
                {
                    TabelaProjekataRadnika.Children.Add(new TextBlock { Text = "Radnik trenutno ne radi ni na jednom projektu.", Foreground = Brushes.Gray, FontStyle = FontStyles.Italic, Margin = new Thickness(0, 10, 0, 0) });
                }

                PrikaziPanel(PanelDetaljiRadnika);
            };

            GlavnaListaRadnikaSadrzaj.Children.Add(kartica);
        }

        private void DugmeNazadNaRadnike_Click(object sender, RoutedEventArgs e) => PrikaziPanel(PanelZaposleni);

        // ===================== PROJEKTI I ZLATNA TABELA =====================

        private async Task UcitajProjekteIzBaze()
        {
            try
            {
                var odgovor = await klijent.GetAsync("http://projekat-api.test/api/moji-projekti");
                if (odgovor.IsSuccessStatusCode)
                {
                    string json = await odgovor.Content.ReadAsStringAsync();
                    using (JsonDocument doc = JsonDocument.Parse(json))
                    {
                        foreach (JsonElement p in doc.RootElement.EnumerateArray())
                        {
                            string naziv = p.GetProperty("naziv").GetString();
                            string opis = p.GetProperty("opis").GetString() ?? "";
                            string status = p.GetProperty("status").GetString();
                            int radnika = p.GetProperty("radnici_count").GetInt32();
                            int idProjekta = p.GetProperty("id").GetInt32();

                            string datumTekst = p.TryGetProperty("created_at", out JsonElement created) ? "Početak: " + DateTime.Parse(created.GetString()).ToString("d. MMM yyyy") : "";
                            string bojaPocetna = status == "aktivan" ? "#1d4ed8" : status == "u_planu" ? "#b45309" : "#be123c";
                            string bojaKraj = status == "aktivan" ? "#0f172a" : status == "u_planu" ? "#1c1917" : "#1e1b2e";

                            DodajKarticuProjekta(idProjekta, naziv, opis, status, radnika, 0, datumTekst, "", bojaPocetna, bojaKraj);
                        }
                    }
                }
            }
            catch (Exception ex) { MessageBox.Show("Greška: " + ex.Message); }
        }

        private void DodajKarticuProjekta(int idProjekta, string naziv, string opis, string status, int radnika, int online, string datumPocetak, string datumKraj, string bojaPocetna, string bojaKraj)
        {
            Border kartica = new Border { Width = 340, MinHeight = 190, CornerRadius = new CornerRadius(12), Margin = new Thickness(0, 0, 16, 16), Padding = new Thickness(18), Cursor = System.Windows.Input.Cursors.Hand, BorderThickness = new Thickness(1), BorderBrush = new SolidColorBrush(Color.FromArgb(50, 255, 255, 255)) };

            var gradient = new LinearGradientBrush { StartPoint = new System.Windows.Point(0, 0), EndPoint = new System.Windows.Point(1, 1) };
            gradient.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(bojaPocetna), 0));
            gradient.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(bojaKraj), 1));
            kartica.Background = gradient;

            StackPanel glavni = new StackPanel();

            string datumTekst = datumPocetak + (!string.IsNullOrEmpty(datumKraj) ? "\nKraj: " + datumKraj : "");
            glavni.Children.Add(new TextBlock { Text = datumTekst, FontSize = 11, TextAlignment = TextAlignment.Right, Margin = new Thickness(0, 0, 0, 8), Foreground = new SolidColorBrush(Color.FromArgb(160, 255, 255, 255)) });

            WrapPanel naslovRed = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
            naslovRed.Children.Add(new TextBlock { Text = naziv, Foreground = Brushes.White, FontSize = 18, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center });
            naslovRed.Children.Add(new TextBlock { Text = $"👤 {radnika} radnika", FontSize = 12, Foreground = new SolidColorBrush(Color.FromArgb(160, 255, 255, 255)), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) });
            glavni.Children.Add(naslovRed);
            glavni.Children.Add(new TextBlock { Text = opis, FontSize = 12, TextWrapping = TextWrapping.Wrap, LineHeight = 18, Margin = new Thickness(0, 0, 0, 14), Foreground = new SolidColorBrush(Color.FromArgb(160, 255, 255, 255)) });

            Color bojaLampice = (Color)ColorConverter.ConvertFromString(status == "aktivan" ? "#22c55e" : status == "u_planu" ? "#eab308" : "#ef4444");
            string onlineTekst = status == "aktivan" ? $"{online} online" : "";

            StackPanel dno = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            if (!string.IsNullOrEmpty(onlineTekst)) dno.Children.Add(new TextBlock { Text = onlineTekst, FontSize = 12, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0), Foreground = new SolidColorBrush(Color.FromArgb(160, 255, 255, 255)) });
            dno.Children.Add(new Ellipse { Width = 14, Height = 14, Fill = new SolidColorBrush(bojaLampice), VerticalAlignment = VerticalAlignment.Center });
            glavni.Children.Add(dno);

            kartica.Child = glavni;

            // Klik na projekat puni Zlatnu tabelu i otvara SPA
            kartica.MouseLeftButtonUp += async (s, ev) =>
            {
                izabraniProjekatId = idProjekta;
                PrikazNazivProjekta.Text = naziv;
                PrikaziPanel(PanelDetaljiProjekta);
                await OsveziDetaljeProjekta(); // Pozivamo našu novu funkciju
            };

            GlavnaListaProjekataWrap.Children.Add(kartica);
        }

        private ContextMenu NapraviMeniZaRadnika(string ime, int id, string uloga)
        {
            ContextMenu meni = new ContextMenu();

            // NOVA OPCIJA: Otvara profil radnika
            MenuItem opcijaProfil = new MenuItem { Header = "👤 O radniku", FontWeight = FontWeights.Bold };
            opcijaProfil.Click += async (s, ev) =>
            {
                PrikazImeDetaljiRadnika.Text = ime;
                PrikazUlogaDetaljiRadnika.Text = uloga.ToUpper();
                TabelaProjekataRadnika.Children.Clear();
                PrikaziPanel(PanelDetaljiRadnika); // Otvaramo SPA stranicu odmah

                try
                {
                    var res = await klijent.GetAsync($"http://projekat-api.test/api/projekti-radnika/{id}");
                    if (res.IsSuccessStatusCode)
                    {
                        string json = await res.Content.ReadAsStringAsync();
                        using (JsonDocument doc = JsonDocument.Parse(json))
                        {
                            bool ima = false;
                            foreach (JsonElement p in doc.RootElement.EnumerateArray())
                            {
                                ima = true;
                                Border tag = new Border { Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#1E283D")), CornerRadius = new CornerRadius(4), Padding = new Thickness(15, 10, 15, 10), Margin = new Thickness(0, 0, 0, 10) };
                                tag.Child = new TextBlock { Text = p.GetProperty("naziv").GetString(), Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D4AF37")), FontSize = 14, FontWeight = FontWeights.Bold };
                                TabelaProjekataRadnika.Children.Add(tag);
                            }
                            if (!ima) TabelaProjekataRadnika.Children.Add(new TextBlock { Text = "Radnik trenutno ne radi ni na jednom projektu.", Foreground = Brushes.Gray, FontStyle = FontStyles.Italic, Margin = new Thickness(0, 10, 0, 0) });
                        }
                    }
                }
                catch { }
            };

            MenuItem opcijaPoruka = new MenuItem { Header = "💬 Pošalji poruku" };

            // 1. Dugme je inicijalno ugašeno
            MenuItem opcijaUloga = new MenuItem { Header = "⚙️ Promeni ulogu", IsEnabled = false, ToolTip = "Radnik mora imati bar jedan projekat za promenu uloge." };
            opcijaUloga.Click += async (s, ev) => await OtvoriModalUloga(ime, id);

            // 2. Pozivamo proveru projekata - ako ih ima, palimo dugme
            _ = ProveriProjekteRadnika(id, opcijaUloga);

            MenuItem opcijaObrisi = new MenuItem { Header = "🗑️ Obriši radnika", Foreground = Brushes.Red };
            opcijaObrisi.Click += async (s, ev) =>
            {
                if (MessageBox.Show($"Sigurno brišete radnika {ime}?", "Potvrda", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.Yes)
                {
                    var res = await klijent.DeleteAsync($"http://projekat-api.test/api/obrisi-radnika/{id}");
                    if (res.IsSuccessStatusCode) { MessageBox.Show("Radnik obrisan!"); await UcitajRadnikeIzBaze(); }
                }
            };

            meni.Items.Add(opcijaProfil);
            meni.Items.Add(opcijaPoruka);
            meni.Items.Add(opcijaUloga);
            meni.Items.Add(new Separator());
            meni.Items.Add(opcijaObrisi);

            return meni;
        }

        private async Task OsveziDetaljeProjekta()
        {
            TabelaRadnikaNaProjektu.Children.Clear();
            try
            {
                var res = await klijent.GetAsync($"http://projekat-api.test/api/projekti/{izabraniProjekatId}/radnici");
                if (res.IsSuccessStatusCode)
                {
                    string json = await res.Content.ReadAsStringAsync();
                    using (JsonDocument doc = JsonDocument.Parse(json))
                    {
                        bool imaRadnika = false;
                        // Filtriramo i sortiramo: Logistika prva
                        var sviNaProjektu = doc.RootElement.EnumerateArray()
                            .Where(r => r.GetProperty("radi_na_projektu").GetBoolean())
                            .OrderBy(r => r.GetProperty("role").GetString() == "logistika" ? 0 : 1)
                            .ToList();

                        if (!sviNaProjektu.Any())
                        {
                            TabelaRadnikaNaProjektu.Children.Add(new TextBlock { Text = "Nema dodeljenih radnika.", Foreground = Brushes.Gray, FontStyle = FontStyles.Italic, Margin = new Thickness(0, 5, 0, 0) });
                            return;
                        }

                        foreach (JsonElement r in sviNaProjektu)
                        {
                            string ime = r.GetProperty("name").GetString();
                            string uloga = r.GetProperty("role").GetString();
                            int id = r.GetProperty("id").GetInt32();

                            // Ako je logistika - ROZE pozadina, beo tekst. Radnik - ZLATNA pozadina, crn tekst.
                            string bojaPozadine = uloga == "logistika" ? "#ec4899" : "#D4AF37";
                            string bojaTeksta = uloga == "logistika" ? "#ffffff" : "#0A1428";

                            Border tag = new Border { Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(bojaPozadine)), CornerRadius = new CornerRadius(4), Padding = new Thickness(12, 6, 12, 6), Margin = new Thickness(0, 0, 10, 10), Cursor = System.Windows.Input.Cursors.Hand };
                            tag.Child = new TextBlock { Text = SkratiIme(ime), Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(bojaTeksta)), FontWeight = FontWeights.Bold, FontSize = 13 };

                            // Klik otvara meni koji već ima u sebi "O radniku", "Obriši", itd.
                            tag.MouseLeftButtonUp += (s, ev) =>
                            {
                                var meni = NapraviMeniZaRadnika(ime, id, uloga);
                                tag.ContextMenu = meni;
                                meni.IsOpen = true;
                            };

                            TabelaRadnikaNaProjektu.Children.Add(tag);
                        }
                        if (!imaRadnika) TabelaRadnikaNaProjektu.Children.Add(new TextBlock { Text = "Nema dodeljenih radnika.", Foreground = Brushes.Gray, FontStyle = FontStyles.Italic, Margin = new Thickness(0, 5, 0, 0) });
                    }
                }
            }
            catch { }
        }

        private async void DugmeNazadNaProjekte_Click(object sender, RoutedEventArgs e)
        {
            PrikaziPanel(PanelProjekti);
            GlavnaListaProjekataWrap.Children.Clear();
            await UcitajProjekteIzBaze();
        }

        private async void DugmeObrisiProjekat_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Da li ste sigurni da želite da obrišete ovaj projekat?", "Brisanje", MessageBoxButton.YesNo, MessageBoxImage.Error) == MessageBoxResult.Yes)
            {
                var res = await klijent.DeleteAsync($"http://projekat-api.test/api/obrisi-projekat/{izabraniProjekatId}");
                if (res.IsSuccessStatusCode)
                {
                    MessageBox.Show("Projekat obrisan.");
                    DugmeNazadNaProjekte_Click(null, null);
                    await UcitajRadnikeIzBaze();
                }
            }
        }

        // ===================== OSTALA LOGIKA KAO PRE =====================
        private async Task ProveriProjekteRadnika(int radnikId, MenuItem opcijaUloga)
        {
            try
            {
                var odgovor = await klijent.GetAsync($"http://projekat-api.test/api/projekti-radnika/{radnikId}");
                if (odgovor.IsSuccessStatusCode) { string json = await odgovor.Content.ReadAsStringAsync(); using (JsonDocument doc = JsonDocument.Parse(json)) { opcijaUloga.IsEnabled = doc.RootElement.EnumerateArray().Any(); } }
            }
            catch { }
        }

        private async Task OtvoriModalUloga(string ime, int radnikId)
        {
            trenutniRadnikId = radnikId; TxtNaslovModalaUloga.Text = "PROMENI ULOGU: " + ime.ToUpper(); TxtPodNaslovModalaUloga.Text = $"Izaberite projekat i novu ulogu za {ime}."; ComboProjekti.Items.Clear();
            try
            {
                var odgovor = await klijent.GetAsync($"http://projekat-api.test/api/projekti-radnika/{radnikId}");
                if (odgovor.IsSuccessStatusCode) { string json = await odgovor.Content.ReadAsStringAsync(); using (JsonDocument doc = JsonDocument.Parse(json)) { foreach (JsonElement p in doc.RootElement.EnumerateArray()) ComboProjekti.Items.Add(new ComboBoxItem { Content = p.GetProperty("naziv").GetString(), Tag = p.GetProperty("id").GetInt32() }); if (ComboProjekti.Items.Count > 0) ComboProjekti.SelectedIndex = 0; } }
            }
            catch (Exception ex) { MessageBox.Show("Greška: " + ex.Message); return; }
            ModalPromeniUlogu.Visibility = Visibility.Visible;
        }

        private void DugmeZatvoriModalUloga_Click(object sender, RoutedEventArgs e) => ModalPromeniUlogu.Visibility = Visibility.Collapsed;
        private async void DugmeSacuvajUlogu_Click(object sender, RoutedEventArgs e)
        {
            if (ComboUloge.SelectedItem == null) { MessageBox.Show("Molimo izaberite ulogu."); return; }

            string izabranaUloga = (ComboUloge.SelectedItem as ComboBoxItem).Content.ToString();

            var podaci = new { uloga = izabranaUloga };
            var sadrzaj = new StringContent(JsonSerializer.Serialize(podaci), Encoding.UTF8, "application/json");

            var odgovor = await klijent.PutAsync($"http://projekat-api.test/api/promeni-ulogu/{trenutniRadnikId}", sadrzaj);

            if (odgovor.IsSuccessStatusCode)
            {
                MessageBox.Show("Uloga promenjena!");
                ModalPromeniUlogu.Visibility = Visibility.Collapsed;
                await UcitajRadnikeIzBaze();
                // Ako si na strani projekta, osveži i zlatnu tabelu
                if (PanelDetaljiProjekta.Visibility == Visibility.Visible) await OsveziDetaljeProjekta();
            }
        }
        private void DugmeSakrijRadnike_Click(object sender, RoutedEventArgs e) => PanelListaRadnika.Visibility = PanelListaRadnika.Visibility == Visibility.Visible ? Visibility.Collapsed : Visibility.Visible;
        private void DugmeOdjava_Click(object sender, RoutedEventArgs e) { if (MessageBox.Show("Da li ste sigurni da želite da se odjavite?", "Odjava", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes) { odjavaUToku = true; new MainWindow().Show(); this.Close(); } }
        private void Window_Closing(object sender, CancelEventArgs e) { if (!odjavaUToku && MessageBox.Show("Da li ste sigurni da želite da izađete?", "Gašenje", MessageBoxButton.YesNo, MessageBoxImage.Warning) == MessageBoxResult.No) e.Cancel = true; }
        private void DugmeOtvoriModalRadnik_Click(object sender, RoutedEventArgs e) => ModalDodajRadnika.Visibility = Visibility.Visible;
        private void DugmeZatvoriModalRadnik_Click(object sender, RoutedEventArgs e) => ModalDodajRadnika.Visibility = Visibility.Collapsed;

        private async void DugmeSacuvajRadnika_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(UnosNoviIme.Text) || string.IsNullOrWhiteSpace(UnosNoviUsername.Text) || string.IsNullOrWhiteSpace(UnosNoviEmail.Text) || string.IsNullOrWhiteSpace(UnosNoviSifra.Password)) { MessageBox.Show("Molimo vas popunite sva polja.", "Upozorenje", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            try
            {
                var podaci = new { name = UnosNoviIme.Text, username = UnosNoviUsername.Text, email = UnosNoviEmail.Text, password = UnosNoviSifra.Password }; var sadrzaj = new StringContent(JsonSerializer.Serialize(podaci), Encoding.UTF8, "application/json"); var odgovor = await klijent.PostAsync("http://projekat-api.test/api/dodaj-radnika", sadrzaj);
                if (odgovor.IsSuccessStatusCode) { MessageBox.Show("Radnik uspešno dodat!", "Uspeh", MessageBoxButton.OK, MessageBoxImage.Information); UnosNoviIme.Clear(); UnosNoviUsername.Clear(); UnosNoviEmail.Clear(); UnosNoviSifra.Clear(); ModalDodajRadnika.Visibility = Visibility.Collapsed; await UcitajRadnikeIzBaze(); } else MessageBox.Show("Sistemska greška.", "Greška", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex) { MessageBox.Show("Greška: " + ex.Message, "Greška", MessageBoxButton.OK, MessageBoxImage.Error); }
        }

        private void DugmeOtvoriModalProjekat_Click(object sender, RoutedEventArgs e) => ModalDodajProjekat.Visibility = Visibility.Visible;
        private void DugmeZatvoriModalProjekat_Click(object sender, RoutedEventArgs e) => ModalDodajProjekat.Visibility = Visibility.Collapsed;

        private async void DugmeSacuvajProjekat_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(UnosProjekatNaziv.Text) || string.IsNullOrWhiteSpace(UnosProjekatKlijent.Text)) { MessageBox.Show("Naziv i klijent su obavezni.", "Upozorenje", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            string status = (UnosProjekatStatus.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "u_planu";
            try
            {
                var podaci = new { naziv = UnosProjekatNaziv.Text, opis = UnosProjekatOpis.Text, klijent = UnosProjekatKlijent.Text, status = status }; var sadrzaj = new StringContent(JsonSerializer.Serialize(podaci), Encoding.UTF8, "application/json"); var odgovor = await klijent.PostAsync("http://projekat-api.test/api/dodaj-projekat", sadrzaj);
                if (odgovor.IsSuccessStatusCode) { MessageBox.Show("Projekat je uspešno dodat!"); UnosProjekatNaziv.Clear(); UnosProjekatOpis.Clear(); UnosProjekatKlijent.Clear(); ModalDodajProjekat.Visibility = Visibility.Collapsed; GlavnaListaProjekataWrap.Children.Clear(); await UcitajProjekteIzBaze(); }
            }
            catch (Exception ex) { MessageBox.Show("Greška: " + ex.Message); }
        }

        private async void DugmeKonfigurisiRadnike_Click(object sender, RoutedEventArgs e)
        {
            ListaCheckBoxovaRadnika.Children.Clear(); ModalKonfigurisiRadnike.Visibility = Visibility.Visible;
            var res = await klijent.GetAsync($"http://projekat-api.test/api/projekti/{izabraniProjekatId}/radnici");
            if (res.IsSuccessStatusCode) { string json = await res.Content.ReadAsStringAsync(); using (JsonDocument doc = JsonDocument.Parse(json)) { foreach (JsonElement r in doc.RootElement.EnumerateArray()) { ListaCheckBoxovaRadnika.Children.Add(new CheckBox { Content = r.GetProperty("name").GetString(), Tag = r.GetProperty("id").GetInt32(), IsChecked = r.GetProperty("radi_na_projektu").GetBoolean(), Foreground = Brushes.White, Margin = new Thickness(0, 0, 0, 10), FontSize = 14 }); } } }
        }
        private void DugmeZatvoriModalRadniciProjekta_Click(object sender, RoutedEventArgs e) => ModalKonfigurisiRadnike.Visibility = Visibility.Collapsed;

        private async void DugmeSacuvajRadnikeProjekta_Click(object sender, RoutedEventArgs e)
        {
            List<int> obelezeniRadnici = new List<int>(); foreach (var element in ListaCheckBoxovaRadnika.Children) { if (element is CheckBox cb && cb.IsChecked == true) obelezeniRadnici.Add((int)cb.Tag); }
            var podaci = new { radnici = obelezeniRadnici }; var sadrzaj = new StringContent(JsonSerializer.Serialize(podaci), Encoding.UTF8, "application/json");
            var res = await klijent.PostAsync($"http://projekat-api.test/api/projekti/{izabraniProjekatId}/radnici", sadrzaj);
            if (res.IsSuccessStatusCode)
            {
                MessageBox.Show("Radnici uspešno ažurirani!");
                ModalKonfigurisiRadnike.Visibility = Visibility.Collapsed;
                await UcitajRadnikeIzBaze();
                await OsveziDetaljeProjekta(); // <--- OVO odmah osvežava zlatnu tabelu!
            }
        }

        private async void DugmeIzmeniProjekat_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var res = await klijent.GetAsync($"http://projekat-api.test/api/projekti/{izabraniProjekatId}");
                if (res.IsSuccessStatusCode) { string json = await res.Content.ReadAsStringAsync(); using (JsonDocument doc = JsonDocument.Parse(json)) { UnosIzmeniProjekatNaziv.Text = doc.RootElement.GetProperty("naziv").GetString(); UnosIzmeniProjekatOpis.Text = doc.RootElement.GetProperty("opis").GetString() ?? ""; UnosIzmeniProjekatKlijent.Text = doc.RootElement.GetProperty("klijent").GetString(); string status = doc.RootElement.GetProperty("status").GetString(); foreach (ComboBoxItem item in UnosIzmeniProjekatStatus.Items) { if (item.Content.ToString() == status) item.IsSelected = true; } } ModalIzmeniProjekat.Visibility = Visibility.Visible; }
            }
            catch (Exception ex) { MessageBox.Show("Greška: " + ex.Message); }
        }
        private void DugmeZatvoriModalIzmeniProjekat_Click(object sender, RoutedEventArgs e) => ModalIzmeniProjekat.Visibility = Visibility.Collapsed;

        private async void DugmeSacuvajIzmenjenProjekat_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(UnosIzmeniProjekatNaziv.Text) || string.IsNullOrWhiteSpace(UnosIzmeniProjekatKlijent.Text)) { MessageBox.Show("Naziv i klijent su obavezni."); return; }
            string status = (UnosIzmeniProjekatStatus.SelectedItem as ComboBoxItem)?.Content.ToString() ?? "u_planu";
            var podaci = new { naziv = UnosIzmeniProjekatNaziv.Text, opis = UnosIzmeniProjekatOpis.Text, klijent = UnosIzmeniProjekatKlijent.Text, status = status };
            var sadrzaj = new StringContent(JsonSerializer.Serialize(podaci), Encoding.UTF8, "application/json");
            var odgovor = await klijent.PutAsync($"http://projekat-api.test/api/izmeni-projekat/{izabraniProjekatId}", sadrzaj);
            if (odgovor.IsSuccessStatusCode) { MessageBox.Show("Projekat izmenjen!"); ModalIzmeniProjekat.Visibility = Visibility.Collapsed; PrikazNazivProjekta.Text = podaci.naziv; await UcitajRadnikeIzBaze(); }
        }
    }
}