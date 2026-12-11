using Bloxstrap.Fullstrap;

namespace Bloxstrap.UI.Elements.Dialogs
{
    public partial class TransactionsDialog
    {
        public TransactionsDialog()
        {
            InitializeComponent();

            TransactionList.ItemsSource = Strakens.Transactions;
            EmptyText.Visibility = Strakens.Transactions.Count == 0 ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
        }
    }
}
