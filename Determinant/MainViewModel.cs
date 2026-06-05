using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace Determinant
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private int _matrixSize = 3;
        private string _matrixInput = "";
        private double _result;
        private int _progress;
        private bool _isCalculating;
        private string _statusMessage = "";
        private ObservableCollection<DeterminantResult> _results = new();

        public event PropertyChangedEventHandler? PropertyChanged;

        public int MatrixSize
        {
            get => _matrixSize;
            set
            {
                _matrixSize = value;
                OnPropertyChanged();
                GenerateMatrixInput();
            }
        }

        public string MatrixInput
        {
            get => _matrixInput;
            set
            {
                _matrixInput = value;
                OnPropertyChanged();
            }
        }

        public double Result
        {
            get => _result;
            set
            {
                _result = value;
                OnPropertyChanged();
            }
        }

        public int Progress
        {
            get => _progress;
            set
            {
                _progress = value;
                OnPropertyChanged();
            }
        }

        public bool IsCalculating
        {
            get => _isCalculating;
            set
            {
                _isCalculating = value;
                OnPropertyChanged();
                ((RelayCommand)CalculateCommand).RaiseCanExecuteChanged();
            }
        }

        public string StatusMessage
        {
            get => _statusMessage;
            set
            {
                _statusMessage = value;
                OnPropertyChanged();
            }
        }

        public ObservableCollection<DeterminantResult> Results
        {
            get => _results;
            set
            {
                _results = value;
                OnPropertyChanged();
            }
        }

        public ICommand CalculateCommand { get; }
        public ICommand GenerateRandomMatrixCommand { get; }
        public ICommand LoadResultsCommand { get; }
        public ICommand ClearResultsCommand { get; }

        public MainViewModel()
        {
            CalculateCommand = new RelayCommand(async _ => await CalculateDeterminantAsync(), _ => !IsCalculating);
            GenerateRandomMatrixCommand = new RelayCommand(_ => GenerateRandomMatrix());
            LoadResultsCommand = new RelayCommand(async _ => await LoadResultsFromDatabaseAsync());
            ClearResultsCommand = new RelayCommand(async _ => await ClearResultsAsync());

            GenerateMatrixInput();
        }

        private void GenerateMatrixInput()
        {
            var sb = new StringBuilder();
            for (int i = 0; i < MatrixSize; i++)
            {
                for (int j = 0; j < MatrixSize; j++)
                {
                    sb.Append("0");
                    if (j < MatrixSize - 1) sb.Append(" ");
                }
                if (i < MatrixSize - 1) sb.AppendLine();
            }
            MatrixInput = sb.ToString();
        }

        private void GenerateRandomMatrix()
        {
            var random = new Random();
            var sb = new StringBuilder();
            for (int i = 0; i < MatrixSize; i++)
            {
                for (int j = 0; j < MatrixSize; j++)
                {
                    sb.Append(random.Next(-10, 11));
                    if (j < MatrixSize - 1) sb.Append(" ");
                }
                if (i < MatrixSize - 1) sb.AppendLine();
            }
            MatrixInput = sb.ToString();
        }

        private async Task CalculateDeterminantAsync()
        {
            try
            {
                IsCalculating = true;
                Progress = 0;
                StatusMessage = "Вычисление определителя...";

                var matrix = ParseMatrix(MatrixInput);
                if (matrix == null)
                {
                    StatusMessage = "Ошибка: неверный формат матрицы";
                    return;
                }

                if (matrix.GetLength(0) != matrix.GetLength(1))
                {
                    StatusMessage = "Ошибка: матрица должна быть квадратной";
                    return;
                }

                var stopwatch = Stopwatch.StartNew();
                var progress = new Progress<int>(value => Progress = value);

                var determinant = await Task.Run(() =>
                    CalculateDeterminantRecursive(matrix, progress));

                stopwatch.Stop();

                Result = determinant;
                StatusMessage = $"Вычислено за {stopwatch.ElapsedMilliseconds} мс";

                // Сохранение результата в БД
                var result = new DeterminantResult
                {
                    MatrixSize = matrix.GetLength(0),
                    DeterminantValue = determinant,
                    MatrixData = MatrixInput,
                    CalculationDate = DateTime.Now,
                    CalculationTimeMs = stopwatch.ElapsedMilliseconds
                };

                await DbHelper.SaveDeterminantResultAsync(result);
                StatusMessage += " | Результат сохранен в БД";

                await LoadResultsFromDatabaseAsync();
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка: {ex.Message}";
            }
            finally
            {
                IsCalculating = false;
                Progress = 100;
            }
        }

        private double[,]? ParseMatrix(string input)
        {
            try
            {
                var lines = input.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                int size = lines.Length;
                var matrix = new double[size, size];

                for (int i = 0; i < size; i++)
                {
                    var values = lines[i].Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                    if (values.Length != size) return null;

                    for (int j = 0; j < size; j++)
                    {
                        matrix[i, j] = double.Parse(values[j]);
                    }
                }
                return matrix;
            }
            catch
            {
                return null;
            }
        }

        private double CalculateDeterminantRecursive(double[,] matrix, IProgress<int> progress, int depth = 0)
        {
            int n = matrix.GetLength(0);

            // Обновление прогресса
            int totalOperations = GetEstimatedOperations(n);
            int currentProgress = (int)((double)depth / n * 100);
            progress.Report(Math.Min(currentProgress, 100));

            // Базовые случаи
            if (n == 1) return matrix[0, 0];
            if (n == 2) return matrix[0, 0] * matrix[1, 1] - matrix[0, 1] * matrix[1, 0];

            double determinant = 0;

            // Разложение по первой строке (метод Лапласа)
            for (int col = 0; col < n; col++)
            {
                var minor = GetMinor(matrix, 0, col);
                double sign = (col % 2 == 0) ? 1 : -1;
                determinant += sign * matrix[0, col] * CalculateDeterminantRecursive(minor, progress, depth + 1);
            }

            return determinant;
        }

        private double[,] GetMinor(double[,] matrix, int rowToRemove, int colToRemove)
        {
            int n = matrix.GetLength(0);
            var minor = new double[n - 1, n - 1];

            for (int i = 0, mi = 0; i < n; i++)
            {
                if (i == rowToRemove) continue;
                for (int j = 0, mj = 0; j < n; j++)
                {
                    if (j == colToRemove) continue;
                    minor[mi, mj] = matrix[i, j];
                    mj++;
                }
                mi++;
            }
            return minor;
        }

        private int GetEstimatedOperations(int n)
        {
            // Приблизительная оценка количества операций для прогресс-бара
            if (n <= 2) return 1;
            return n * GetEstimatedOperations(n - 1);
        }

        public async Task LoadResultsFromDatabaseAsync()
        {
            try
            {
                var results = await DbHelper.LoadResultsAsync();
                Results.Clear();
                foreach (var result in results)
                {
                    Results.Add(result);
                }
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка загрузки результатов: {ex.Message}";
            }
        }

        private async Task ClearResultsAsync()
        {
            try
            {
                foreach (var result in Results)
                {
                    await DbHelper.DeleteResultAsync(result.Id);
                }
                Results.Clear();
                StatusMessage = "Результаты очищены";
            }
            catch (Exception ex)
            {
                StatusMessage = $"Ошибка очистки: {ex.Message}";
            }
        }

        protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}