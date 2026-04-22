using VillaRentalApp.Services;
using Microsoft.Maui.Graphics;

namespace VillaRentalApp.Views.Pages
{
    public class NationalityData
    {
        public string Nationality { get; set; } = "";
        public int Count { get; set; }
        public double Percentage { get; set; }
        public Color ChartColor { get; set; } = Colors.Blue;
    }

    public partial class NationalityAnalyticsPage : ContentPage
    {
        private readonly SQLiteService _sqliteService;
        private List<NationalityData> _data = new();

        private static readonly Color[] ChartColors = new[]
        {
            Color.FromArgb("#512DA8"), // Purple
            Color.FromArgb("#FF6F00"), // Orange
            Color.FromArgb("#00897B"), // Teal
            Color.FromArgb("#D32F2F"), // Red
            Color.FromArgb("#1976D2"), // Blue
            Color.FromArgb("#388E3C"), // Green
            Color.FromArgb("#F57C00"), // Dark Orange
            Color.FromArgb("#7B1FA2"), // Dark Purple
            Color.FromArgb("#0288D1"), // Light Blue
            Color.FromArgb("#C2185B")  // Pink
        };

        public NationalityAnalyticsPage(SQLiteService sqliteService)
        {
            InitializeComponent();
            _sqliteService = sqliteService;

            // Setup chart drawables
            BarChartView.Drawable = new BarChartDrawable(() => _data);
            LineChartView.Drawable = new LineChartDrawable(() => _data);
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await LoadDataAsync();
        }

        private async Task LoadDataAsync()
        {
            LoadingIndicator.IsRunning = true;

            try
            {
                // Get all reservations with customer data
                var reservations = await _sqliteService.GetReservationsAsync();
                var customers = await _sqliteService.GetCustomersAsync();
                var nationalities = await _sqliteService.GetNationalitiesAsync();

                // Create lookup dictionaries
                var customerDict = customers.ToDictionary(c => c.Custom_ID, c => c);
                var nationalityDict = nationalities.ToDictionary(n => n.Nat_ID, n => n);

                // Count visitors by nationality
                var nationalityCounts = new Dictionary<string, int>();
                int totalVisitors = 0;

                foreach (var reservation in reservations)
                {
                    int visitors = reservation.NumOfVisitors + reservation.Kids;
                    totalVisitors += visitors;

                    // Get customer's nationality
                    if (customerDict.TryGetValue(reservation.Custom_ID ?? "", out var customer))
                    {
                        var natId = customer.Nat_ID ?? "Unknown";
                        var natName = nationalityDict.TryGetValue(natId, out var nat) 
                            ? nat.Nationallity 
                            : "Unknown";

                        if (!nationalityCounts.ContainsKey(natName))
                            nationalityCounts[natName] = 0;

                        // nationalityCounts[natName] += visitors;
                        nationalityCounts[natName] += 1;
                    }
                }

                // Convert to NationalityData list
                _data = nationalityCounts
                    .OrderByDescending(kvp => kvp.Value)
                    .Select((kvp, index) => new NationalityData
                    {
                        Nationality = kvp.Key,
                        Count = kvp.Value,
                        Percentage = totalVisitors > 0 ? (kvp.Value * 100.0 / totalVisitors) : 0,
                        ChartColor = ChartColors[index % ChartColors.Length]
                    })
                    .ToList();

                // Update summary cards
                TotalVisitorsLabel.Text = totalVisitors.ToString();
                TotalCountriesLabel.Text = _data.Count.ToString();
                AvgPerCountryLabel.Text = _data.Count > 0 ? $"{totalVisitors / _data.Count:F1}" : "0";

                // Refresh charts
                BarChartView.Invalidate();
                LineChartView.Invalidate();

                // Build data table
                BuildDataTable();
            }
            catch (Exception ex)
            {
                await DisplayAlert("Error", $"Failed to load data: {ex.Message}", "OK");
            }
            finally
            {
                LoadingIndicator.IsRunning = false;
            }
        }

        private void BuildDataTable()
        {
            DataTableContainer.Children.Clear();

            // Add header (already has title)

            // Header row
            var headerGrid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitionCollection
                {
                    new ColumnDefinition { Width = new GridLength(1.5, GridUnitType.Star) },
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Star }
                },
                BackgroundColor = Color.FromArgb("#512DA8"),
                Padding = new Thickness(15, 10)
            };

            AddTableLabel(headerGrid, 0, "Country", true, Colors.White);
            AddTableLabel(headerGrid, 1, "Visitors", true, Colors.White);
            AddTableLabel(headerGrid, 2, "Percentage", true, Colors.White);

            DataTableContainer.Children.Add(headerGrid);

            // Data rows
            bool alternate = false;
            foreach (var item in _data)
            {
                var rowGrid = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitionCollection
                    {
                        new ColumnDefinition { Width = new GridLength(1.5, GridUnitType.Star) },
                        new ColumnDefinition { Width = GridLength.Star },
                        new ColumnDefinition { Width = GridLength.Star }
                    },
                    BackgroundColor = alternate ? Color.FromArgb("#F5F5F5") : Colors.White,
                    Padding = new Thickness(15, 12)
                };

                // Color indicator + country name
                var nameStack = new HorizontalStackLayout { Spacing = 10 };
                var colorBox = new BoxView
                {
                    Color = item.ChartColor,
                    WidthRequest = 16,
                    HeightRequest = 16,
                    CornerRadius = 4,
                    VerticalOptions = LayoutOptions.Center
                };
                var nameLabel = new Label
                {
                    Text = item.Nationality,
                    FontSize = 14,
                    TextColor = Colors.Black,
                    VerticalOptions = LayoutOptions.Center
                };
                nameStack.Children.Add(colorBox);
                nameStack.Children.Add(nameLabel);
                rowGrid.Add(nameStack, 0, 0);

                AddTableLabel(rowGrid, 1, item.Count.ToString(), false, Colors.Black);
                AddTableLabel(rowGrid, 2, $"{item.Percentage:F1}%", false, Colors.Black);

                DataTableContainer.Children.Add(rowGrid);
                alternate = !alternate;
            }
        }

        private void AddTableLabel(Grid grid, int column, string text, bool bold, Color color)
        {
            var label = new Label
            {
                Text = text,
                FontSize = bold ? 13 : 14,
                FontAttributes = bold ? FontAttributes.Bold : FontAttributes.None,
                TextColor = color,
                HorizontalOptions = column == 0 ? LayoutOptions.Start : LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };
            grid.Add(label, column, 0);
        }
    }

    // Bar Chart Drawable
    public class BarChartDrawable : IDrawable
    {
        private readonly Func<List<NationalityData>> _dataProvider;

        public BarChartDrawable(Func<List<NationalityData>> dataProvider)
        {
            _dataProvider = dataProvider;
        }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            var data = _dataProvider();
            if (data == null || data.Count == 0)
            {
                DrawNoData(canvas, dirtyRect);
                return;
            }

            float padding = 40;
            float chartWidth = dirtyRect.Width - (padding * 2);
            float chartHeight = dirtyRect.Height - (padding * 2);
            float barWidth = chartWidth / data.Count;
            float maxValue = data.Max(d => d.Count);

            // Draw axes
            canvas.StrokeColor = Colors.Gray;
            canvas.StrokeSize = 1;
            canvas.DrawLine(padding, padding, padding, dirtyRect.Height - padding); // Y-axis
            canvas.DrawLine(padding, dirtyRect.Height - padding, dirtyRect.Width - padding, dirtyRect.Height - padding); // X-axis

            // Draw bars
            for (int i = 0; i < data.Count; i++)
            {
                var item = data[i];
                float barHeight = (item.Count / (float)maxValue) * chartHeight;
                float x = padding + (i * barWidth) + (barWidth * 0.1f);
                float y = dirtyRect.Height - padding - barHeight;
                float width = barWidth * 0.8f;

                // Draw bar
                canvas.FillColor = item.ChartColor;
                canvas.FillRoundedRectangle(x, y, width, barHeight, 4);

                // Draw value on top
                canvas.FontColor = Colors.Black;
                canvas.FontSize = 12;
                canvas.DrawString(item.Count.ToString(), x + (width / 2), y - 5, HorizontalAlignment.Center);

                // Draw label at bottom
                canvas.FontSize = 10;
                canvas.DrawString(item.Nationality.Length > 8 ? item.Nationality.Substring(0, 8) + "." : item.Nationality, 
                    x + (width / 2), dirtyRect.Height - padding + 15, HorizontalAlignment.Center);
            }
        }

        private void DrawNoData(ICanvas canvas, RectF dirtyRect)
        {
            canvas.FontColor = Colors.Gray;
            canvas.FontSize = 16;
            canvas.DrawString("No data available", dirtyRect.Width / 2, dirtyRect.Height / 2, HorizontalAlignment.Center);
        }
    }

    // Line Chart Drawable
    public class LineChartDrawable : IDrawable
    {
        private readonly Func<List<NationalityData>> _dataProvider;

        public LineChartDrawable(Func<List<NationalityData>> dataProvider)
        {
            _dataProvider = dataProvider;
        }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            var data = _dataProvider();
            if (data == null || data.Count == 0)
            {
                DrawNoData(canvas, dirtyRect);
                return;
            }

            float padding = 40;
            float chartWidth = dirtyRect.Width - (padding * 2);
            float chartHeight = dirtyRect.Height - (padding * 2);

            // Calculate cumulative values
            var cumulative = new List<int>();
            int sum = 0;
            foreach (var item in data)
            {
                sum += item.Count;
                cumulative.Add(sum);
            }

            float maxValue = cumulative.Max();
            float pointSpacing = chartWidth / (data.Count - 1);

            // Draw axes
            canvas.StrokeColor = Colors.Gray;
            canvas.StrokeSize = 1;
            canvas.DrawLine(padding, padding, padding, dirtyRect.Height - padding); // Y-axis
            canvas.DrawLine(padding, dirtyRect.Height - padding, dirtyRect.Width - padding, dirtyRect.Height - padding); // X-axis

            // Draw grid lines
            canvas.StrokeColor = Color.FromArgb("#E0E0E0");
            canvas.StrokeDashPattern = new float[] { 5, 5 };
            for (int i = 1; i <= 4; i++)
            {
                float y = padding + (chartHeight / 4 * i);
                canvas.DrawLine(padding, y, dirtyRect.Width - padding, y);
            }
            canvas.StrokeDashPattern = null;

            // Draw line
            canvas.StrokeColor = Color.FromArgb("#512DA8");
            canvas.StrokeSize = 3;

            var path = new PathF();
            for (int i = 0; i < cumulative.Count; i++)
            {
                float x = padding + (i * pointSpacing);
                float y = dirtyRect.Height - padding - (cumulative[i] / maxValue * chartHeight);

                if (i == 0)
                    path.MoveTo(x, y);
                else
                    path.LineTo(x, y);
            }
            canvas.DrawPath(path);

            // Draw points
            canvas.FillColor = Color.FromArgb("#512DA8");
            for (int i = 0; i < cumulative.Count; i++)
            {
                float x = padding + (i * pointSpacing);
                float y = dirtyRect.Height - padding - (cumulative[i] / maxValue * chartHeight);
                canvas.FillCircle(x, y, 5);

                // Draw value
                canvas.FontColor = Colors.Black;
                canvas.FontSize = 11;
                canvas.DrawString(cumulative[i].ToString(), x, y - 15, HorizontalAlignment.Center);
            }
        }

        private void DrawNoData(ICanvas canvas, RectF dirtyRect)
        {
            canvas.FontColor = Colors.Gray;
            canvas.FontSize = 16;
            canvas.DrawString("No data available", dirtyRect.Width / 2, dirtyRect.Height / 2, HorizontalAlignment.Center);
        }
    }
}
