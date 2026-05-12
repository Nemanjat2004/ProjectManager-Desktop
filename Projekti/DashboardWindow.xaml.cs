using System.ComponentModel;
using System.Windows;

namespace ProjektiDesktop
{
    public partial class DashboardWindow : Window
    {
        // Ova promenljiva nam služi da znamo da li korisnik izlazi skroz na 'X' ili se samo odjavljuje
        private bool odjavaUToku = false;

        public DashboardWindow()
        {
            InitializeComponent();
        }

        // Akcija kada korisnik klikne na dugme "Odjavi se"
        private void DugmeOdjava_Click(object sender, RoutedEventArgs e)
        {
            MessageBoxResult odgovor = MessageBox.Show("Da li ste sigurni da želite da se odjavite sa profila?", "Odjava", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (odgovor == MessageBoxResult.Yes)
            {
                odjavaUToku = true; // Postavljamo zastavicu da ne bi iskočio i onaj drugi prozor za X

                // Otvaramo Login prozor ponovo
                MainWindow loginProzor = new MainWindow();
                loginProzor.Show();

                // Gasimo Kontrolnu tablu
                this.Close();
            }
        }

        // Akcija kada korisnik klikne na 'X' (gašenje aplikacije)
        private void Window_Closing(object sender, CancelEventArgs e)
        {
            // Ako se samo odjavljuje, puštamo ga da prođe i ne pitamo ništa
            if (odjavaUToku) return;

            MessageBoxResult odgovor = MessageBox.Show("Da li ste sigurni da želite da izađete iz aplikacije?", "Gašenje", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            // Ako korisnik klikne "No", otkazujemo gašenje (e.Cancel = true)
            if (odgovor == MessageBoxResult.No)
            {
                e.Cancel = true;
            }
        }
    }
}