using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using NAudio.Wave;

namespace SignalGenerator
{
    public partial class AddSignalWindow : Window
    {
        public MainWindow.SignalComponent ResultSignal { get; private set; }

        // Поля для записи
        private WaveInEvent microphoneInput;
        private WaveFileWriter waveFileWriter;
        private string tempPath = "temp_rec.wav";
        private float[] audioBuffer;
        private int sampleRate = 44100;

        public AddSignalWindow()
        {
            InitializeComponent();
            LoadRecordingDevices();
            comboSignalType.SelectedIndex = 0;
        }

        private void LoadRecordingDevices()
        {
            comboAudioDevices.Items.Clear();
            for (int i = 0; i < WaveIn.DeviceCount; i++)
            {
                var caps = WaveIn.GetCapabilities(i);
                comboAudioDevices.Items.Add(caps.ProductName);
            }
            if (comboAudioDevices.Items.Count > 0) comboAudioDevices.SelectedIndex = 0;
        }

        private void TypeChanged(object sender, SelectionChangedEventArgs e)
        {
            if (panelMathParameters == null || panelAudioParameters == null) return;

            if (comboSignalType.SelectedIndex == 4) // Речевой
            {
                panelMathParameters.Visibility = Visibility.Collapsed;
                panelAudioParameters.Visibility = Visibility.Visible;
            }
            else
            {
                panelMathParameters.Visibility = Visibility.Visible;
                panelAudioParameters.Visibility = Visibility.Collapsed;
            }
        }

        private void StartRecording_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                microphoneInput = new WaveInEvent();
                microphoneInput.DeviceNumber = comboAudioDevices.SelectedIndex; // ВОТ ТУТ ВЫБОР УСТРОЙСТВА
                microphoneInput.WaveFormat = new WaveFormat(sampleRate, 1);

                microphoneInput.DataAvailable += (s, a) => waveFileWriter.Write(a.Buffer, 0, a.BytesRecorded);
                microphoneInput.RecordingStopped += (s, a) => {
                    waveFileWriter?.Dispose();
                    LoadToBuffer(tempPath);
                };

                waveFileWriter = new WaveFileWriter(tempPath, microphoneInput.WaveFormat);
                microphoneInput.StartRecording();

                btnStartRecord.IsEnabled = false;
                btnStopRecord.IsEnabled = true;
                lblAudioStatus.Text = "Запись идет...";
            }
            catch (Exception ex) { MessageBox.Show("Ошибка микрофона: " + ex.Message); }
        }

        private void StopRecording_Click(object sender, RoutedEventArgs e)
        {
            microphoneInput?.StopRecording();
            btnStartRecord.IsEnabled = true;
            btnStopRecord.IsEnabled = false;
            lblAudioStatus.Text = "Запись готова";
        }

        private void OpenWavFile_Click(object sender, RoutedEventArgs e)
        {
            var ofd = new Microsoft.Win32.OpenFileDialog { Filter = "WAV|*.wav" };
            if (ofd.ShowDialog() == true) { LoadToBuffer(ofd.FileName); lblAudioStatus.Text = "Файл загружен"; }
        }

        private void LoadToBuffer(string path)
        {
            using (var reader = new AudioFileReader(path))
            {
                audioBuffer = new float[reader.Length / 4];
                reader.Read(audioBuffer, 0, audioBuffer.Length);
                sampleRate = reader.WaveFormat.SampleRate;
            }
        }

        private void FinalAdd_Click(object sender, RoutedEventArgs e)
        {
            ResultSignal = new MainWindow.SignalComponent
            {
                SignalTypeName = (comboSignalType.SelectedItem as ComboBoxItem).Content.ToString(),
                Amplitude = double.Parse(txtParam1.Text),
                Frequency = double.Parse(txtParam2.Text),
                AdditionalParameter = double.Parse(txtParam3.Text),
                AudioData = audioBuffer, // Передаем буфер звука
                AudioSampleRate = sampleRate,
                AudioStartOffset = double.Parse(txtAudioStart.Text)
            };
            this.DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => this.DialogResult = false;
    }
}