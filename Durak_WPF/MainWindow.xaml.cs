using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Durak_WPF
{
    public enum PlayerId { Player, Bot1, Bot2 }

    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        private Random rnd = new Random();
        private List<Card> deck = new List<Card>();

        private List<Card> Bot1Hand = new List<Card>();
        private List<Card> Bot2Hand = new List<Card>();

        public ObservableCollection<Card> PlayerHand { get; set; } = new ObservableCollection<Card>();
        public ObservableCollection<BattlePair> TableCards { get; set; } = new ObservableCollection<BattlePair>();

        private List<PlayerId> ActivePlayers = new List<PlayerId>();

        private PlayerId _attacker;
        private PlayerId _defender;

        private int _deckCount;
        public int DeckCount { get => _deckCount; set { _deckCount = value; OnPropertyChanged(); } }

        private int _bot1CardCount;
        public int Bot1CardCount { get => _bot1CardCount; set { _bot1CardCount = value; OnPropertyChanged(); } }

        private int _bot2CardCount;
        public int Bot2CardCount { get => _bot2CardCount; set { _bot2CardCount = value; OnPropertyChanged(); } }

        private string _trumpSuit;
        public string TrumpSuit { get => _trumpSuit; set { _trumpSuit = value; OnPropertyChanged(); } }
        public string TrumpColor => (TrumpSuit == "♥️" || TrumpSuit == "♦️") ? "#FF4444" : "White";

        private string _statusText = "Начало игры";
        public string StatusText { get => _statusText; set { _statusText = value; OnPropertyChanged(); } }

        public MainWindow()
        {
            InitializeComponent();
            DataContext = this;
            StartGame();
        }

        private void StartGame()
        {
            string[] suits = { "♥️", "♠️", "♦️", "♣️" };
            string[] names = { "6", "7", "8", "9", "10", "В", "Д", "К", "Т" };

            deck.Clear(); PlayerHand.Clear(); TableCards.Clear();
            Bot1Hand.Clear(); Bot2Hand.Clear();

            for (int i = 0; i < suits.Length; i++)
                for (int j = 0; j < names.Length; j++)
                    deck.Add(new Card(names[j], suits[i], j));

            for (int i = 0; i < deck.Count; i++)
            {
                int r = rnd.Next(0, deck.Count);
                Card temp = deck[i]; deck[i] = deck[r]; deck[r] = temp;
            }

            Card trumpCard = deck[0];
            TrumpSuit = trumpCard.Suit;
            foreach (var card in deck) if (card.Suit == TrumpSuit) card.IsTrump = true;

            for (int i = 0; i < 6; i++)
            {
                if (deck.Count > 0) { PlayerHand.Add(deck[0]); deck.RemoveAt(0); }
                if (deck.Count > 0) { Bot1Hand.Add(deck[0]); deck.RemoveAt(0); }
                if (deck.Count > 0) { Bot2Hand.Add(deck[0]); deck.RemoveAt(0); }
            }

            Bot1CardCount = Bot1Hand.Count;
            Bot2CardCount = Bot2Hand.Count;
            DeckCount = deck.Count;

            ActivePlayers.Clear();
            ActivePlayers.Add(PlayerId.Player);
            ActivePlayers.Add(PlayerId.Bot1);
            ActivePlayers.Add(PlayerId.Bot2);

            _attacker = PlayerId.Player;
            _defender = PlayerId.Bot1;
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            if (ActivePlayers.Count <= 1) return;

            string text = "";

            if (_attacker == PlayerId.Player) text = "Ваш хід";
            else if (_attacker == PlayerId.Bot1) text = "Хід Бота 1";
            else if (_attacker == PlayerId.Bot2) text = "Хід Бота 2";

            if (_defender == PlayerId.Player) text += " (Ви відбиваєтесь)";
            else if (_defender == PlayerId.Bot1) text += " (Бот 1 відбивається)";
            else if (_defender == PlayerId.Bot2) text += " (Бот 2 відбивається)";

            StatusText = text;
        }

        private PlayerId GetNextPlayer(PlayerId current)
        {
            PlayerId[] order = { PlayerId.Player, PlayerId.Bot1, PlayerId.Bot2 };
            int currentIndex = Array.IndexOf(order, current);

            for (int i = 1; i <= 3; i++)
            {
                int nextIndex = (currentIndex + i) % 3;
                if (ActivePlayers.Contains(order[nextIndex]))
                {
                    return order[nextIndex];
                }
            }
            return current;
        }

        private int GetHandCount(PlayerId player)
        {
            if (player == PlayerId.Player) return PlayerHand.Count;
            if (player == PlayerId.Bot1) return Bot1Hand.Count;
            return Bot2Hand.Count;
        }

        private string GetPlayerName(PlayerId player)
        {
            if (player == PlayerId.Player) return "Ви";
            if (player == PlayerId.Bot1) return "Бот 1";
            return "Бот 2";
        }

        private void Card_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (sender is FrameworkElement element && element.DataContext is Card clickedCard)
            {
                clickedCard.IsSelected = !clickedCard.IsSelected;
            }
        }

        private void PlayButton_Click(object sender, RoutedEventArgs e)
        {
            if (!ActivePlayers.Contains(PlayerId.Player)) return;

            var selectedCards = PlayerHand.Where(c => c.IsSelected).ToList();
            if (selectedCards.Count == 0) return;

            if (_attacker == PlayerId.Player)
            {
                if (TableCards.Count == 0)
                {
                    string firstCardName = selectedCards[0].Name;
                    if (selectedCards.Any(c => c.Name != firstCardName))
                    {
                        MessageBox.Show("Для першого ходу виберіть карти однакового номіналу!", "Помилка", MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                }
                else
                {
                    CheckTossRules(selectedCards);
                    if (selectedCards.Count == 0) return;
                }

                ExecutePlayerToss(selectedCards);
            }
            else if (_defender == PlayerId.Player)
            {
                if (selectedCards.Count > 1)
                {
                    MessageBox.Show("Для захисту виберіть тільки ОДНУ карту!", "Помилка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var defCard = selectedCards[0];
                var targetPair = TableCards.FirstOrDefault(p => !p.HasDefenseCard);

                if (targetPair != null)
                {
                    bool canDefend = (defCard.Suit == targetPair.AttackCard.Suit && defCard.Power > targetPair.AttackCard.Power) ||
                                     (defCard.IsTrump && !targetPair.AttackCard.IsTrump);

                    if (canDefend)
                    {
                        defCard.IsSelected = false;
                        PlayerHand.Remove(defCard);
                        targetPair.DefenseCard = defCard;

                        if (ActivePlayers.Contains(PlayerId.Bot1) && _attacker == PlayerId.Bot1) Bot1TryAddCards();
                        else if (ActivePlayers.Contains(PlayerId.Bot2) && _attacker == PlayerId.Bot2) Bot2TryAddCards();
                    }
                    else MessageBox.Show("Ця карта не б'є атаку бота!", "Помилка", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            else
            {
                CheckTossRules(selectedCards);
                if (selectedCards.Count == 0) return;

                ExecutePlayerToss(selectedCards);
            }
        }

        private void CheckTossRules(List<Card> selectedCards)
        {
            var tableRanks = new HashSet<string>();
            foreach (var pair in TableCards)
            {
                tableRanks.Add(pair.AttackCard.Name);
                if (pair.HasDefenseCard) tableRanks.Add(pair.DefenseCard.Name);
            }

            foreach (var card in selectedCards.ToList())
            {
                if (!tableRanks.Contains(card.Name))
                {
                    MessageBox.Show("Можна підкидати тільки карти такого ж номіналу, що вже є на столі!", "Помилка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    selectedCards.Clear();
                    return;
                }
            }

            int unbeatCards = TableCards.Count(p => !p.HasDefenseCard);
            if (unbeatCards + selectedCards.Count > GetHandCount(_defender))
            {
                MessageBox.Show("У захисника не вистачить карт, щоб відбити стільки!", "Помилка", MessageBoxButton.OK, MessageBoxImage.Warning);
                selectedCards.Clear();
                return;
            }
        }

        private void ExecutePlayerToss(List<Card> selectedCards)
        {
            foreach (var card in selectedCards)
            {
                card.IsSelected = false;
                PlayerHand.Remove(card);
                TableCards.Add(new BattlePair(card));
            }

            if (_defender == PlayerId.Bot1) Bot1Defend();
            else if (_defender == PlayerId.Bot2) Bot2Defend();

            if (ActivePlayers.Contains(PlayerId.Bot1) && _attacker == PlayerId.Bot1) Bot1TryAddCards();
            else if (ActivePlayers.Contains(PlayerId.Bot2) && _attacker == PlayerId.Bot2) Bot2TryAddCards();
        }

        private void PassButton_Click(object sender, RoutedEventArgs e)
        {
            if (TableCards.Count == 0) return;

            bool defenderTookCards = TableCards.Any(p => !p.HasDefenseCard);

            if (defenderTookCards)
            {
                foreach (var pair in TableCards)
                {
                    if (_defender == PlayerId.Player) { PlayerHand.Add(pair.AttackCard); if (pair.HasDefenseCard) PlayerHand.Add(pair.DefenseCard); }
                    else if (_defender == PlayerId.Bot1) { Bot1Hand.Add(pair.AttackCard); if (pair.HasDefenseCard) Bot1Hand.Add(pair.DefenseCard); }
                    else if (_defender == PlayerId.Bot2) { Bot2Hand.Add(pair.AttackCard); if (pair.HasDefenseCard) Bot2Hand.Add(pair.DefenseCard); }
                }
            }

            TableCards.Clear();

            while (PlayerHand.Count < 6 && deck.Count > 0) { PlayerHand.Add(deck[0]); deck.RemoveAt(0); }
            while (Bot1Hand.Count < 6 && deck.Count > 0) { Bot1Hand.Add(deck[0]); deck.RemoveAt(0); }
            while (Bot2Hand.Count < 6 && deck.Count > 0) { Bot2Hand.Add(deck[0]); deck.RemoveAt(0); }

            Bot1CardCount = Bot1Hand.Count;
            Bot2CardCount = Bot2Hand.Count;
            DeckCount = deck.Count;

            foreach (var card in PlayerHand) card.IsSelected = false;

            CheckWinConditions();

            if (ActivePlayers.Count <= 1) return;

            if (defenderTookCards)
            {
                _attacker = GetNextPlayer(_defender);
            }
            else
            {
                _attacker = ActivePlayers.Contains(_defender) ? _defender : GetNextPlayer(_defender);
            }

            _defender = GetNextPlayer(_attacker);

            StartNextTurn();
        }

        private void CheckWinConditions()
        {
            if (deck.Count == 0)
            {
                if (ActivePlayers.Contains(PlayerId.Player) && PlayerHand.Count == 0)
                {
                    ActivePlayers.Remove(PlayerId.Player);
                    MessageBox.Show("Ви вийшли з гри! Чекаємо, поки боти дограють.", "Перемога!");
                }
                if (ActivePlayers.Contains(PlayerId.Bot1) && Bot1Hand.Count == 0)
                {
                    ActivePlayers.Remove(PlayerId.Bot1);
                    MessageBox.Show("Бот 1 вийшов з гри!", "Мінус один");
                }
                if (ActivePlayers.Contains(PlayerId.Bot2) && Bot2Hand.Count == 0)
                {
                    ActivePlayers.Remove(PlayerId.Bot2);
                    MessageBox.Show("Бот 2 вийшов з гри!", "Мінус один");
                }
            }

            if (ActivePlayers.Count == 1)
            {
                string loserName = GetPlayerName(ActivePlayers[0]);
                StatusText = $"Гра закінчена. Дурнем залишився(лась): {loserName}";
                MessageBox.Show($"Гра закінчена! {loserName} програв(ла)!", "Кінець гри", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else if (ActivePlayers.Count == 0)
            {
                StatusText = "Нічия!";
                MessageBox.Show("Гра закінчена! Нічия! У всіх одночасно закінчилися карти.", "Кінець гри", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void StartNextTurn()
        {
            UpdateStatus();

            if (_defender == PlayerId.Player)
            {
                if (_attacker == PlayerId.Bot1) Bot1Attack();
                else Bot2Attack();
            }
            else if (_attacker != PlayerId.Player && _defender != PlayerId.Player)
            {
                if (_attacker == PlayerId.Bot1) Bot1Attack();
                else Bot2Attack();

                while (true)
                {
                    bool defended = false;
                    if (_defender == PlayerId.Bot1) defended = Bot1Defend();
                    else defended = Bot2Defend();

                    if (!defended) break;

                    bool tossed = false;
                    if (_attacker == PlayerId.Bot1) tossed = Bot1TryAddCards();
                    else tossed = Bot2TryAddCards();

                    if (!tossed) break;
                }
            }
        }

        private void Bot1Attack()
        {
            if (!ActivePlayers.Contains(PlayerId.Bot1) || Bot1Hand.Count == 0) return;
            var attackCard = Bot1Hand.OrderBy(c => c.IsTrump ? 1 : 0).ThenBy(c => c.Power).First();
            Bot1Hand.Remove(attackCard); Bot1CardCount = Bot1Hand.Count;
            TableCards.Add(new BattlePair(attackCard));
        }

        private bool Bot1Defend()
        {
            if (!ActivePlayers.Contains(PlayerId.Bot1)) return true;
            foreach (var pair in TableCards.Where(p => !p.HasDefenseCard))
            {
                Card defCard = null;
                foreach (var card in Bot1Hand)
                {
                    if (card.Suit == pair.AttackCard.Suit && card.Power > pair.AttackCard.Power) { defCard = card; break; }
                    else if (card.IsTrump && !pair.AttackCard.IsTrump) { defCard = card; break; }
                }
                if (defCard != null) { Bot1Hand.Remove(defCard); pair.DefenseCard = defCard; }
            }
            Bot1CardCount = Bot1Hand.Count;
            return TableCards.All(p => p.HasDefenseCard);
        }

        private bool Bot1TryAddCards()
        {
            if (!ActivePlayers.Contains(PlayerId.Bot1)) return false;
            bool added = false;
            var tableRanks = new HashSet<string>();
            foreach (var p in TableCards) { tableRanks.Add(p.AttackCard.Name); if (p.HasDefenseCard) tableRanks.Add(p.DefenseCard.Name); }

            var cardsToAdd = Bot1Hand.Where(c => tableRanks.Contains(c.Name)).OrderBy(c => c.IsTrump ? 1 : 0).ThenBy(c => c.Power).ToList();
            foreach (var c in cardsToAdd)
            {
                if (TableCards.Count(p => !p.HasDefenseCard) < GetHandCount(_defender))
                {
                    Bot1Hand.Remove(c); TableCards.Add(new BattlePair(c)); added = true;
                }
            }
            Bot1CardCount = Bot1Hand.Count;
            return added;
        }

        private void Bot2Attack()
        {
            if (!ActivePlayers.Contains(PlayerId.Bot2) || Bot2Hand.Count == 0) return;
            var attackCard = Bot2Hand.OrderBy(c => c.IsTrump ? 1 : 0).ThenBy(c => c.Power).First();
            Bot2Hand.Remove(attackCard); Bot2CardCount = Bot2Hand.Count;
            TableCards.Add(new BattlePair(attackCard));
        }

        private bool Bot2Defend()
        {
            if (!ActivePlayers.Contains(PlayerId.Bot2)) return true;
            foreach (var pair in TableCards.Where(p => !p.HasDefenseCard))
            {
                Card defCard = null;
                foreach (var card in Bot2Hand)
                {
                    if (card.Suit == pair.AttackCard.Suit && card.Power > pair.AttackCard.Power) { defCard = card; break; }
                    else if (card.IsTrump && !pair.AttackCard.IsTrump) { defCard = card; break; }
                }
                if (defCard != null) { Bot2Hand.Remove(defCard); pair.DefenseCard = defCard; }
            }
            Bot2CardCount = Bot2Hand.Count;
            return TableCards.All(p => p.HasDefenseCard);
        }

        private bool Bot2TryAddCards()
        {
            if (!ActivePlayers.Contains(PlayerId.Bot2)) return false;
            bool added = false;
            var tableRanks = new HashSet<string>();
            foreach (var p in TableCards) { tableRanks.Add(p.AttackCard.Name); if (p.HasDefenseCard) tableRanks.Add(p.DefenseCard.Name); }

            var cardsToAdd = Bot2Hand.Where(c => tableRanks.Contains(c.Name)).OrderBy(c => c.IsTrump ? 1 : 0).ThenBy(c => c.Power).ToList();
            foreach (var c in cardsToAdd)
            {
                if (TableCards.Count(p => !p.HasDefenseCard) < GetHandCount(_defender))
                {
                    Bot2Hand.Remove(c); TableCards.Add(new BattlePair(c)); added = true;
                }
            }
            Bot2CardCount = Bot2Hand.Count;
            return added;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class ObservableObject : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }

    public class Card : ObservableObject
    {
        public string Name { get; set; }
        public string Suit { get; set; }
        public int Power { get; set; }
        public bool IsTrump { get; set; }
        public string Color => (Suit == "♥️" || Suit == "♦️") ? "#FF4444" : "White";

        private bool _isSelected;
        public bool IsSelected { get => _isSelected; set { _isSelected = value; OnPropertyChanged(); } }

        public Card(string name, string suit, int power)
        {
            Name = name; Suit = suit; Power = power; IsTrump = false; IsSelected = false;
        }
    }

    public class BattlePair : ObservableObject
    {
        public Card AttackCard { get; set; }
        private Card _defenseCard;
        public Card DefenseCard
        {
            get => _defenseCard;
            set { _defenseCard = value; OnPropertyChanged(); OnPropertyChanged(nameof(HasDefenseCard)); OnPropertyChanged(nameof(DefenseVisibility)); }
        }
        public bool HasDefenseCard => DefenseCard != null;
        public Visibility DefenseVisibility => HasDefenseCard ? Visibility.Visible : Visibility.Hidden;

        public BattlePair(Card attackCard) { AttackCard = attackCard; }
    }
}