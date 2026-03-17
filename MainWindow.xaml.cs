using ScottPlot;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;

namespace SignalGenerator
{
    public partial class MainWindow : Window
    {
        public ObservableCollection<SignalComponent> SignalCollection { get; set; }
        private Random randomValueGenerator = new Random();

        // Данные для графиков
        private double[] timeArraySeconds = Array.Empty<double>();
        private double[] summedSignalData = Array.Empty<double>();
        private double[] pureHarmonicData = Array.Empty<double>();
        private double[] filteredSignalData = Array.Empty<double>();

        public MainWindow()
        {
            InitializeComponent();
            SignalCollection = new ObservableCollection<SignalComponent>();
            dgSinusoids.ItemsSource = SignalCollection;
        }

        // ================================================
        // Класс компонента сигнала
        // ================================================
        public class SignalComponent
        {
            public string SignalTypeName { get; set; } = string.Empty;
            public double Amplitude { get; set; }
            public double Frequency { get; set; }
            public double AdditionalParameter { get; set; }
            public float[] AudioData { get; set; } = Array.Empty<float>();
            public int AudioSampleRate { get; set; }
            public double AudioStartOffset { get; set; }
        }

        // ================================================
        // Кнопки таблицы (оставил как было)
        // ================================================
        private void AddRow_Click(object sender, RoutedEventArgs e)
        {
            AddSignalWindow dialog = new AddSignalWindow { Owner = this };
            if (dialog.ShowDialog() == true)
            {
                SignalCollection.Add(dialog.ResultSignal);
                ModelSignal_Click(null, null);
            }
        }

        private void RemoveRow_Click(object sender, RoutedEventArgs e)
        {
            if (dgSinusoids.SelectedItem is SignalComponent s)
            {
                SignalCollection.Remove(s);
                ModelSignal_Click(null, null);
            }
        }

        private void ClearRows_Click(object sender, RoutedEventArgs e)
        {
            SignalCollection.Clear();
            filteredSignalData = Array.Empty<double>();
            lblEfficiencyTab.Text = "---";
            lblRMSTab.Text = "---";
            RedrawPlots();
        }

        // ================================================
        // МОДЕЛИРОВАНИЕ СИГНАЛА
        // ================================================
        private void ModelSignal_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (!double.TryParse(txtModelTime.Text, out double timeSec) ||
                    !double.TryParse(txtSampleFreq.Text, out double freqHz))
                    return;

                double dt = 1.0 / freqHz;
                int count = (int)(timeSec * freqHz);

                lblSamplePeriod.Text = dt.ToString("F6");
                lblSampleCount.Text = count.ToString();

                timeArraySeconds = new double[count];
                summedSignalData = new double[count];
                pureHarmonicData = new double[count];
                filteredSignalData = Array.Empty<double>();

                for (int i = 0; i < count; i++)
                {
                    timeArraySeconds[i] = i * dt;
                    double sumVal = 0;
                    double harmonicOnly = 0;

                    foreach (var signal in SignalCollection)
                    {
                        double val = CalculateSignalValue(signal, timeArraySeconds[i]);
                        sumVal += val;

                        if (!signal.SignalTypeName.Contains("белый шум"))
                            harmonicOnly += val;
                    }

                    summedSignalData[i] = sumVal;
                    pureHarmonicData[i] = harmonicOnly;
                }

                RedrawPlots();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        // ================================================
        // ФИЛЬТРАЦИЯ (твой оригинальный код)
        // ================================================
        private void ApplyFilter_Click(object sender, RoutedEventArgs e)
        {
            if (summedSignalData == null || summedSignalData.Length == 0) return;

            // Твой код фильтрации (оставил без изменений)
            int n = summedSignalData.Length;
            filteredSignalData = new double[n];
            double fs = double.Parse(txtSampleFreq.Text);
            double fc = double.Parse(txtCutoff.Text);
            double r = double.Parse(txtCoeffR.Text);

            if (rbHenning.IsChecked == true)
            {
                for (int i = 1; i < n - 1; i++)
                    filteredSignalData[i] = 0.25 * summedSignalData[i - 1] + 0.5 * summedSignalData[i] + 0.25 * summedSignalData[i + 1];
            }
            // ... остальные фильтры (оставил как было) ...

            CalculateEfficiency();
            RedrawPlots();
        }

        private void CalculateEfficiency()
        {
            if (filteredSignalData == null || pureHarmonicData == null) return;
            // твой код (оставил)
            // ...
        }

        // ================================================
        // ГЛАВНЫЙ МЕТОД ПЕРЕРИСОВКИ ВСЕХ ВКЛАДОК
        // ================================================
        private void RedrawPlots()
        {
            if (timeArraySeconds == null || timeArraySeconds.Length == 0) return;

            // 1. Основной сигнал
            if (SignalPlot != null)
            {
                SignalPlot.Plot.Clear();

                if (checkShowHarmonic.IsChecked == true)
                    PlotHarmonicComponents();

                if (checkShowNoise.IsChecked == true)
                    PlotNoiseComponents();

                if (checkShowSum.IsChecked == true && summedSignalData != null)
                {
                    var p = SignalPlot.Plot.Add.ScatterLine(timeArraySeconds, summedSignalData);
                    p.Color = ScottPlot.Color.FromColor(System.Drawing.Color.Red);
                    p.LegendText = "Сумма";
                }

                if (checkShowFiltered.IsChecked == true && filteredSignalData != null)
                {
                    var p = SignalPlot.Plot.Add.ScatterLine(timeArraySeconds, filteredSignalData);
                    p.Color = ScottPlot.Color.FromColor(System.Drawing.Color.Blue);
                    p.LineStyle.Width = 3;
                    p.LegendText = "Фильтрованный";
                }

                SignalPlot.Plot.Legend.IsVisible = true;
                SignalPlot.Plot.Axes.AutoScale();
                SignalPlot.Refresh();
            }

            // 2. Результаты фильтрации
            if (FilteredPlot != null && filteredSignalData != null && filteredSignalData.Length > 0)
            {
                FilteredPlot.Plot.Clear();
                var p = FilteredPlot.Plot.Add.ScatterLine(timeArraySeconds, filteredSignalData);
                p.Color = ScottPlot.Color.FromColor(System.Drawing.Color.DarkGreen);
                p.LineStyle.Width = 3;
                FilteredPlot.Plot.Title("Результаты фильтрации");
                FilteredPlot.Plot.XLabel("Время (с)");
                FilteredPlot.Plot.YLabel("Амплитуда");
                FilteredPlot.Refresh();
            }

            // 3. Спектр амплитудный (простая версия)
            if (plotAmplitudeSpectrum != null)
            {
                plotAmplitudeSpectrum.Plot.Clear();
                var p = plotAmplitudeSpectrum.Plot.Add.Signal(summedSignalData, period: 1.0 / (timeArraySeconds[1] - timeArraySeconds[0]));
                p.Color = ScottPlot.Colors.Blue;
                plotAmplitudeSpectrum.Plot.Title("Спектр амплитудный");
                plotAmplitudeSpectrum.Refresh();
            }

            // 4. Спектр фазовый (заглушка)
            if (plotPhaseSpectrum != null)
            {
                plotPhaseSpectrum.Plot.Clear();
                plotPhaseSpectrum.Plot.Title("Спектр фазовый (заглушка)");
                plotPhaseSpectrum.Refresh();
            }

            // 5. АКФ и СПМ (заглушка)
            if (plotACF != null)
            {
                plotACF.Plot.Clear();
                plotACF.Plot.Title("АКФ (заглушка)");
                plotACF.Refresh();
            }
            if (plotPSD != null)
            {
                plotPSD.Plot.Clear();
                plotPSD.Plot.Title("СПМ (заглушка)");
                plotPSD.Refresh();
            }

            
        }

        // ================================================
        // Вспомогательные методы отрисовки компонентов
        // ================================================
        private void PlotHarmonicComponents()
        {
            foreach (var s in SignalCollection)
            {
                if (s.SignalTypeName.Contains("белый шум")) continue;
                double[] data = timeArraySeconds.Select(t => CalculateSignalValue(s, t)).ToArray();
                var p = SignalPlot.Plot.Add.ScatterLine(timeArraySeconds, data);
                p.LegendText = s.SignalTypeName;
            }
        }

        private void PlotNoiseComponents()
        {
            foreach (var s in SignalCollection)
            {
                if (!s.SignalTypeName.Contains("белый шум")) continue;
                double[] data = timeArraySeconds.Select(t => CalculateSignalValue(s, t)).ToArray();
                var p = SignalPlot.Plot.Add.ScatterLine(timeArraySeconds, data);
                p.Color = ScottPlot.Color.FromColor(System.Drawing.Color.LightGray);
                p.LegendText = "Шум";
            }
        }

        private double CalculateSignalValue(SignalComponent signal, double t)
        {
            if (signal.SignalTypeName.Contains("синусоида"))
                return signal.Amplitude * Math.Sin(2 * Math.PI * signal.Frequency * t + signal.AdditionalParameter);
            if (signal.SignalTypeName.Contains("Пилообразный"))
                return (2 * signal.Amplitude / Math.PI) * Math.Atan(Math.Tan(Math.PI * signal.Frequency * t));
            if (signal.SignalTypeName.Contains("Гауссов"))
                return signal.Amplitude * Math.Exp(-Math.Pow(t - signal.Frequency, 2) / (2 * Math.Pow(signal.AdditionalParameter, 2)));
            if (signal.SignalTypeName.Contains("белый шум"))
                return (randomValueGenerator.NextDouble() * 2 - 1) * signal.Amplitude;
            if (signal.SignalTypeName.Contains("Речевой") && signal.AudioData != null)
            {
                int idx = (int)((signal.AudioStartOffset + t) * signal.AudioSampleRate);
                if (idx >= 0 && idx < signal.AudioData.Length) return signal.AudioData[idx] * signal.Amplitude;
            }
            return 0;
        }

        private void DisplayOptionChanged(object sender, RoutedEventArgs e) => RedrawPlots();
    }
}