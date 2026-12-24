using System;
using System.Speech.Recognition;
using System.Speech.Synthesis;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using DailyAgent.Services;

namespace DailyAgent
{
    public partial class MainWindow : Window
    {
        private readonly SpeechRecognitionEngine _recognizer;
        private readonly SpeechSynthesizer _synthesizer = new SpeechSynthesizer();
        private readonly AssistantService _assistant;
        private readonly DispatcherTimer _reminderTimer;
        private bool _listening;

        public MainWindow()
        {
            InitializeComponent();
            var store = new LocalStore();
            _assistant = new AssistantService(store.Load(), store);
            _assistant.ReminderDue += message => Dispatcher.Invoke(() =>
            {
                AddMessage(message);
                Speak(message);
            });

            try
            {
                _recognizer = new SpeechRecognitionEngine();
                _recognizer.LoadGrammar(new DictationGrammar());
                _recognizer.SetInputToDefaultAudioDevice();
                _recognizer.SpeechRecognized += (sender, args) =>
                {
                    if (args.Result.Confidence >= 0.55)
                    {
                        Dispatcher.Invoke(() => ProcessCommand(args.Result.Text));
                    }
                };
            }
            catch (Exception exception)
            {
                AddMessage("Voice recognition isn't available: " + exception.Message);
            }

            _reminderTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
            _reminderTimer.Tick += (sender, args) => _assistant.CheckReminders();
            _reminderTimer.Start();
            _assistant.CheckReminders();
            AddMessage("Ready. Try: \"add note buy tea\" or \"remind me to stretch in 20 minutes\".");
        }

        private void ListenButton_Click(object sender, RoutedEventArgs e)
        {
            if (_recognizer == null)
            {
                AddMessage("Voice recognition is unavailable on this device. You can still type commands.");
                return;
            }

            try
            {
                if (_listening)
                {
                    _recognizer.RecognizeAsyncCancel();
                    _listening = false;
                    ListenButton.Content = "Start listening";
                }
                else
                {
                    _recognizer.RecognizeAsync(RecognizeMode.Multiple);
                    _listening = true;
                    ListenButton.Content = "Stop listening";
                }
            }
            catch (InvalidOperationException exception)
            {
                AddMessage("Couldn't change microphone state: " + exception.Message);
            }
        }

        private void SendButton_Click(object sender, RoutedEventArgs e)
        {
            ProcessCommand(CommandInput.Text);
        }

        private void CommandInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) ProcessCommand(CommandInput.Text);
        }

        private void ProcessCommand(string command)
        {
            if (string.IsNullOrWhiteSpace(command)) return;
            AddMessage("You: " + command);
            CommandInput.Clear();
            var response = _assistant.Handle(command);
            AddMessage("Agent: " + response);
            Speak(response);
        }

        private void AddMessage(string message)
        {
            Conversation.Items.Add(message);
            Conversation.ScrollIntoView(Conversation.Items[Conversation.Items.Count - 1]);
        }

        private void Speak(string message)
        {
            try
            {
                _synthesizer.SpeakAsyncCancelAll();
                _synthesizer.SpeakAsync(message);
            }
            catch (InvalidOperationException)
            {
                AddMessage("Text-to-speech is unavailable; the response is shown above.");
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            if (_listening) _recognizer?.RecognizeAsyncCancel();
            _recognizer?.Dispose();
            _synthesizer.Dispose();
            _reminderTimer.Stop();
            base.OnClosed(e);
        }
    }
}
