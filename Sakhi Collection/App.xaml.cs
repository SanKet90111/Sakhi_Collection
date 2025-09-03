using OfficeOpenXml;

namespace Sakhi_Collection
{
    public partial class App : Application
    {
        public static Sakhi_Collection.Services.DatabaseService Database { get; private set; }

        public App()
        {
            ExcelPackage.License.SetNonCommercialPersonal("Sanket Magdum");


            InitializeComponent();

            string dbPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "sakhi.db3"
            );
            Database = new Sakhi_Collection.Services.DatabaseService(dbPath);

            MainPage = new NavigationPage(new Sakhi_Collection.Pages.LoginPage());
        }
    }
}
