using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using System.Windows.Input;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using ProjectITTOP.Models;
using ProjectITTOP.Services;

namespace ProjectITTOP.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private readonly SteamParserService _parserService;
        private List<SteamGame> _allFetchedGames = new();

        private bool _isRefreshing;
        private string _searchQuery = string.Empty;
        private string _selectedSortOption;
        private string _selectedRegion;

        public ObservableCollection<SteamGame> Games { get; } = new();
        public List<string> SortOptions { get; } = new() { "Популярность", "Цена (дешевые)", "Цена (дорогие)", "Скидка (%)" };
        public List<string> Regions { get; } = new() { "Россия", "Украина", "Казахстан" };

        public bool IsRefreshing
        {
            get => _isRefreshing;
            set { _isRefreshing = value; OnPropertyChanged(); }
        }

        public string SearchQuery
        {
            get => _searchQuery;
            set { _searchQuery = value; OnPropertyChanged(); ApplyFiltersAndSort(); }
        }

        public string SelectedSortOption
        {
            get => _selectedSortOption;
            set { _selectedSortOption = value; OnPropertyChanged(); ApplyFiltersAndSort(); }
        }

        public string SelectedRegion
        {
            get => _selectedRegion;
            set
            {
                if (_selectedRegion != value)
                {
                    _selectedRegion = value;
                    OnPropertyChanged();
                    Task.Run(async () => await LoadGamesAsync());
                }
            }
        }

        public ICommand LoadGamesCommand { get; }
        public ICommand OpenGameCommand { get; }

        public MainViewModel()
        {
            _parserService = new SteamParserService();
            LoadGamesCommand = new Command(async () => await LoadGamesAsync());
            OpenGameCommand = new Command<SteamGame>(async (game) => await OpenGameAsync(game));

            _selectedSortOption = SortOptions[0];
            _selectedRegion = Regions[0];

            Task.Run(async () => await LoadGamesAsync());
        }

        private async Task LoadGamesAsync()
        {
            IsRefreshing = true;

            string cc = "ru";
            if (SelectedRegion == "Украина") cc = "ua";
            if (SelectedRegion == "Казахстан") cc = "kz";

            _allFetchedGames = await _parserService.GetDiscountsAsync(cc);
            ApplyFiltersAndSort();
        }

        private void ApplyFiltersAndSort()
        {
            var filtered = _allFetchedGames.AsEnumerable();

            // 1. Поиск по названию
            if (!string.IsNullOrWhiteSpace(SearchQuery))
            {
                filtered = filtered.Where(g => g.Title.Contains(SearchQuery, StringComparison.OrdinalIgnoreCase));
            }

            // 2. Сортировка
            filtered = SelectedSortOption switch
            {
                "Цена (дешевые)" => filtered.OrderBy(g => g.PriceValue),
                "Цена (дорогие)" => filtered.OrderByDescending(g => g.PriceValue),
                "Скидка (%)" => filtered.OrderByDescending(g => g.DiscountValue),
                _ => filtered
            };

            // 3. Обновление UI
            MainThread.BeginInvokeOnMainThread(() =>
            {
                Games.Clear();
                foreach (var game in filtered)
                {
                    Games.Add(game);
                }
                IsRefreshing = false;
            });
        }

        private async Task OpenGameAsync(SteamGame game)
        {
            if (game == null || string.IsNullOrWhiteSpace(game.StoreUrl))
                return;

            try
            {
                await Browser.Default.OpenAsync(new Uri(game.StoreUrl), BrowserLaunchMode.SystemPreferred);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Не удалось открыть ссылку: {ex.Message}");
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}