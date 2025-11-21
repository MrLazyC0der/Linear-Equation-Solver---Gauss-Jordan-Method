using System;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace LinearEquationSolver
{
    public partial class MainWindow : Window
    {
        private int numEquations;
        private int numVariables;
        private TextBox[,] matrixInputs;
        private int selectedRow = 0;
        private int selectedCol = 0;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (matrixInputs == null) return;

            if (e.Key == Key.Left) selectedCol = Math.Max(0, selectedCol - 1);
            else if (e.Key == Key.Right) selectedCol = Math.Min(numVariables, selectedCol + 1);
            else if (e.Key == Key.Up) selectedRow = Math.Max(0, selectedRow - 1);
            else if (e.Key == Key.Down) selectedRow = Math.Min(numEquations - 1, selectedRow + 1);

            matrixInputs[selectedRow, selectedCol].Focus();
        }

        private void BtnGenerateMatrix_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(txtEquations.Text, out numEquations) || numEquations <= 0 ||
                !int.TryParse(txtVariables.Text, out numVariables) || numVariables <= 0)
            {
                MessageBox.Show("الرجاء إدخال أعداد صحيحة موجبة.");
                return;
            }

            MatrixGrid.Children.Clear();
            MatrixGrid.Rows = numEquations;
            MatrixGrid.Columns = numVariables + 1;

            matrixInputs = new TextBox[numEquations, numVariables + 1];

            for (int i = 0; i < numEquations; i++)
            {
                for (int j = 0; j <= numVariables; j++)
                {
                    TextBox tb = new TextBox
                    {
                        Width = 60,
                        Height = 35,
                        Margin = new Thickness(3),
                        HorizontalContentAlignment = HorizontalAlignment.Center,
                        VerticalContentAlignment = VerticalAlignment.Center,
                        FontSize = 16
                    };

                    // تلوين الصفوف
                    if (i % 2 == 0)
                        tb.Background = new SolidColorBrush(Color.FromRgb(255, 255, 255));
                    else
                        tb.Background = new SolidColorBrush(Color.FromRgb(200, 200, 200));

                    // placeholder
                    tb.Text = j < numVariables ? $"x{j + 1}" : "C";
                    tb.Foreground = Brushes.Gray;

                    tb.GotFocus += (s, ev) =>
                    {
                        if (tb.Foreground == Brushes.Gray)
                        {
                            tb.Text = "";
                            tb.Foreground = Brushes.Black;
                        }
                    };

                    int r = i, c = j;
                    tb.GotFocus += (s, ev) =>
                    {
                        selectedRow = r;
                        selectedCol = c;
                    };

                    MatrixGrid.Children.Add(tb);
                    matrixInputs[i, j] = tb;
                }
            }

            txtSteps.Text = "";
        }

        private void BtnSolve_Click(object sender, RoutedEventArgs e)
        {
            double[,] A = new double[numEquations, numVariables + 1];

            try
            {
                for (int i = 0; i < numEquations; i++)
                    for (int j = 0; j <= numVariables; j++)
                    {
                        string text = matrixInputs[i, j].Text;
                        if (text.StartsWith("x") || text == "C") text = "0";
                        A[i, j] = double.Parse(text, CultureInfo.InvariantCulture);
                    }
            }
            catch
            {
                MessageBox.Show("الرجاء إدخال قيم رقمية فقط.");
                return;
            }

            txtSteps.Text = "";
            SolveGaussJordan(A);
        }

        private void SolveGaussJordan(double[,] A)
        {
            int pivotRow = 0;
            int pivotCount = 0;
            int stepNum = 1;

            for (int col = 0; col < numVariables && pivotRow < numEquations; col++)
            {
                int pivot = -1;
                for (int r = pivotRow; r < numEquations; r++)
                    if (Math.Abs(A[r, col]) > 1e-9)
                    {
                        pivot = r;
                        break;
                    }
                if (pivot == -1) continue;

                if (pivot != pivotRow)
                {
                    SwapRows(A, pivotRow, pivot);
                    txtSteps.Text += $"{stepNum++}) تم تبديل الصف رقم {pivotRow + 1} مع الصف رقم {pivot + 1}\n";
                    PrintMatrix(A);
                }

                double div = A[pivotRow, col];
                for (int j = 0; j <= numVariables; j++)
                    A[pivotRow, j] /= div;

                txtSteps.Text += $"{stepNum++}) تم ضرب الصف رقم {pivotRow + 1} في معكوس العدد {div} (1/{div}) لجعل العنصر الرئيسي = 1\n";
                PrintMatrix(A);

                for (int r = 0; r < numEquations; r++)
                {
                    if (r == pivotRow) continue;
                    double factor = A[r, col];
                    if (Math.Abs(factor) < 1e-9) continue;

                    for (int c = 0; c <= numVariables; c++)
                        A[r, c] -= factor * A[pivotRow, c];

                    txtSteps.Text += $"{stepNum++}) تم ضرب الصف رقم {pivotRow + 1} في العدد {factor} ثم جمعه على الصف رقم {r + 1} للتخلص من العنصر المطلوب\n";
                    PrintMatrix(A);
                }

                pivotRow++;
                pivotCount++;
            }

            for (int i = 0; i < numEquations; i++)
            {
                bool allZero = true;
                for (int j = 0; j < numVariables; j++)
                    if (Math.Abs(A[i, j]) > 1e-9) allZero = false;

                if (allZero && Math.Abs(A[i, numVariables]) > 1e-9)
                {
                    txtSteps.Text += "\n❌ لا يوجد حل (النظام غير متسق)";
                    return;
                }
            }

            if (pivotCount < numVariables)
            {
                txtSteps.Text += "\n♾ عدد لا نهائي من الحلول (بعض المتغيرات حرة)";
                return;
            }

            // الحل النهائي باللون الأصفر
            var defaultColor = txtSteps.Background;
            txtSteps.Background = Brushes.Yellow;

            txtSteps.Text += "\n✔ الحل النهائي:\n";
            for (int i = 0; i < numVariables; i++)
                txtSteps.Text += $"x{i + 1} = {A[i, numVariables]:0.###}\n";

            txtSteps.Background = defaultColor;
        }

        private void SwapRows(double[,] A, int r1, int r2)
        {
            for (int j = 0; j <= numVariables; j++)
            {
                double temp = A[r1, j];
                A[r1, j] = A[r2, j];
                A[r2, j] = temp;
            }
        }

        private void PrintMatrix(double[,] A)
        {
            txtSteps.Text += "المصفوفة الحالية:\n";
            for (int i = 0; i < numEquations; i++)
            {
                for (int j = 0; j <= numVariables; j++)
                    txtSteps.Text += $"{A[i, j]:0.###}\t";
                txtSteps.Text += "\n";
            }
            txtSteps.Text += "\n---------------------------\n";
        }

        private void txtEquations_TextChanged(object sender, TextChangedEventArgs e)
        {

        }
    }
}
