using CapitalEVG.Entity;
using CapitalEVG.Enum;
using System.Runtime.InteropServices.Marshalling;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Ink;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace CapitalEVG;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        Init();
    }

    #region Fields =============================================================

    List<StrategyType> _strategies = new List<StrategyType>() 
    { 
        StrategyType.FIX, 
        StrategyType.CAPITALIZATION,
        StrategyType.PROGRESS,
        StrategyType.DOWNGRADE
    };

    Random _random = new();
    public List<Data>? datas_sv = null;


    #endregion

    #region Methods =============================================================

    private void Init()
    {
        _comboBox.ItemsSource = _strategies;

        _comboBox.SelectionChanged += _comboBox_SelectionChanged;
        _comboBox.SelectedIndex = 0;

        _depo.Text = "100000";
        _startLot.Text = "10";
        _take.Text = "300";
        _stop.Text = "100";
        _comiss.Text = "5";
        _countTrades.Text = "1000";
        _percentProfit.Text = "30";
        _go.Text = "5000";
        _minStartPercent.Text = "20";

    }

    private void _comboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // ComboBox? comboBox = sender as ComboBox;
        ComboBox comboBox = (ComboBox) sender;

        int index = comboBox.SelectedIndex;

        if (datas_sv == null) return;
            
        Draw(datas_sv);

    }

    public void Button_Click(object sender, RoutedEventArgs e)
    {
        List<Data> datas = Calculate();

        datas_sv = datas;

        Draw(datas);
    }

    private List<Data> Calculate()
    {
        decimal depoStart = GetDecimalFromString(_depo.Text);
        int startLot = GetIntFromString(_startLot.Text);
        decimal take= GetDecimalFromString(_take.Text);
        decimal stop= GetDecimalFromString(_stop.Text);
        decimal comiss = GetDecimalFromString(_comiss.Text);
        int countTrades = GetIntFromString(_countTrades.Text);
        decimal percProfit = GetDecimalFromString(_percentProfit.Text);
        decimal minStartPercent = GetDecimalFromString(_minStartPercent.Text);
        decimal go = GetDecimalFromString(_go.Text);

        List<Data> datas = new List<Data>();

        /*
        for (int i=0; i<4; i++)
        {
            Data data = new Data();
            data.StrategyType = _strategies[i];
            
            datas.Add(new Data());
        }
        */

        foreach (StrategyType type in _strategies)
        {
            //Data data = new Data(type);
            //data.StrategyType = type;

            datas.Add(new Data(depoStart, type));
        }

        int lotPercent = startLot;
        decimal percent = startLot*go*100/depoStart; //CAPITALIZATION

        decimal multiply = take / stop;
        int lotProgress = CalculateLot(depoStart, minStartPercent, go); //PROGRESS

        int lotDown = startLot;  //DOWNGRADE

        for (int i=0; i<countTrades; i++)
        {
            int rnd = _random.Next(1, 100);

            if (rnd <= percProfit)
            {
                // Сделка прибыльная
                // ======= 1 strategy =========
                datas[0].ResultDepo += (take - comiss) * startLot;

                // ======= 2 strategy =========

                datas[1].ResultDepo += (take - comiss) * lotPercent;

                int newLot = CalculateLot(datas[1].ResultDepo, percent, go);

                if (lotPercent < newLot) lotPercent = newLot;

                // ======= 3 strategy =========

                datas[2].ResultDepo += (take - comiss) * lotProgress;

                lotProgress = CalculateLot(depoStart, minStartPercent * multiply, go);

                // ======= 4 strategy =========

                datas[3].ResultDepo += (take - comiss) * lotDown;

                lotDown = startLot;
            }
            else
            {
                // Сделка убыточная
                // ======= 1 strategy =========

                datas[0].ResultDepo -= (stop - comiss) * startLot;

                // ======= 2 strategy =========

                datas[1].ResultDepo -= (stop - comiss) * lotPercent;

                // ======= 3 strategy =========

                datas[2].ResultDepo -= (stop - comiss) * lotProgress;

                lotProgress= CalculateLot(depoStart, minStartPercent, go);

                // ======= 4 strategy =========

                datas[3].ResultDepo -= (stop - comiss) * lotDown;

                lotDown /= 2;

                if (lotDown == 0) lotDown = 1;

            }
        }

        _dataGrid.ItemsSource = datas;

        return datas;

    }

    private void Draw(List<Data> datas)
    {
        _canvas.Children.Clear();
        int index = _comboBox.SelectedIndex;

        List<decimal> listEquity = datas[index].GetListEquity();

        int count = listEquity.Count;
        decimal maxEquity = listEquity.Max();
        decimal minEquity = listEquity.Min();

        double stepX = _canvas.ActualWidth / count;
        double koef = (double)(maxEquity - minEquity) / _canvas.ActualHeight;

        double x1 = 0;
        double y1 = _canvas.ActualHeight - (double)(listEquity[0] - minEquity) / koef;
        double y2 = 0;
        
        for (int i = 1; i < count; i++)
        // Рисование "линиями"
        {
            y2 = _canvas.ActualHeight - (double)(listEquity[i] - minEquity) / koef;

            Line _line = new Line() 
            {
                X1 = x1,
                Y1 = y1,
                X2 = x1+stepX,
                Y2 = y2,
                Stroke = Brushes.Brown
            };

            _canvas.Children.Add(_line);

            x1 += stepX;
            y1 = y2;
        }

        // Рисование "точками"
            /*        {
                        y = _canvas.ActualHeight - (double)(listEquity[i] - minEquity) / koef;

                        Ellipse ellipse = new Ellipse()
                        {
                            Width = 2,
                            Height = 2,
                            Stroke = Brushes.Blue
                        };

                        Canvas.SetLeft(ellipse, x);
                        Canvas.SetTop(ellipse, y);

                        _canvas.Children.Add(ellipse);

                        x += stepX;
                    }*/

    }

    private int CalculateLot(decimal currentDepo, decimal percent, decimal go)
    {
        if (percent > 100) percent = 100;

        decimal lot = currentDepo / go / 100 * percent;

        return (int)lot;
    }

    private decimal GetDecimalFromString(string str)
    {
        if (decimal.TryParse(str, out decimal result)) return result;

        return 0;
    }

    private int GetIntFromString(string str)
    {
        if (int.TryParse(str, out int result)) return result;

        return 0;
    }


    #endregion

    private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (datas_sv != null) Draw(datas_sv);
    }
}