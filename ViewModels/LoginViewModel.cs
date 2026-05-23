using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Json;
using WeighBridge.Models;
using WeighBridge.Repositories.Interfaces;
using WeighBridge.Services.Interfaces;
using WeighBridge.ViewModels.Base;
using WeighBridge.Views.Windows;
using System.Net.Http.Json;

namespace WeighBridge.ViewModels
{

    public class LoginViewModel : BaseViewModel
    {
        // ── Fields ──────────────────────────────────────────────
        private string   _operatorId  = string.Empty;
        private string   _password    = string.Empty;
        private UserRole _selectedRole = UserRole.Agent;
        private Shift    _selectedShift = Shift.Morning;
        private string?  _errorMessage;
        private bool     _isBusy;

        // ── Properties ──────────────────────────────────────────
        public string OperatorId
        {
            get => _operatorId;
            set => SetProperty(ref _operatorId, value);
        }

        public string Password
        {
            get => _password;
            set => SetProperty(ref _password, value);
        }

        public UserRole SelectedRole
        {
            get => _selectedRole;
            set => SetProperty(ref _selectedRole, value);
        }

        public Shift SelectedShift
        {
            get => _selectedShift;
            set => SetProperty(ref _selectedShift, value);
        }

        public string? ErrorMessage
        {
            get => _errorMessage;
            set => SetProperty(ref _errorMessage, value);
        }

        public bool IsBusy
        {
            get => _isBusy;
            set => SetProperty(ref _isBusy, value);
        }

        // Shift display items for ComboBox
        public List<ShiftItem> Shifts { get; } = new()
        {
            new ShiftItem { Value = Shift.Morning,   Display = "Morning   (06:00 - 14:00)" },
            new ShiftItem { Value = Shift.Afternoon, Display = "Afternoon (14:00 - 22:00)" },
            new ShiftItem { Value = Shift.Night,     Display = "Night     (22:00 - 06:00)" }
        };

        private ShiftItem _selectedShiftItem = null!;
        public ShiftItem SelectedShiftItem
        {
            get => _selectedShiftItem;
            set
            {
                SetProperty(ref _selectedShiftItem, value);
                if (value != null) SelectedShift = value.Value;
            }
        }

        // ── Commands ────────────────────────────────────────────
        public RelayCommand LoginCommand { get; }

        // ── Constructor ─────────────────────────────────────────
        public LoginViewModel()
        {
            _selectedShiftItem = Shifts[0];
            LoginCommand = new RelayCommand(ExecuteLogin, _ => !IsBusy);
        }

        // ── Logic ───────────────────────────────────────────────
        private async void ExecuteLogin(object? _)
        {
            ErrorMessage = null;
            IsBusy = true;
            System.Diagnostics.Debug.WriteLine($"LOGIN ATTEMPT: '{OperatorId}' / '{Password}'");

            if (string.IsNullOrWhiteSpace(OperatorId) || string.IsNullOrWhiteSpace(Password))
            {
                ErrorMessage = "Please enter Operator ID and Password.";
                IsBusy = false;
                return;
            }

            try
            {
                using var http = new System.Net.Http.HttpClient();
                var response = await http.PostAsJsonAsync(
                    "http://localhost:5101/api/auth/login",
                    new { username = OperatorId, password = Password }
                );

                if (!response.IsSuccessStatusCode)
                {
                    ErrorMessage = $"HTTP {(int)response.StatusCode} - {response.ReasonPhrase}";
                    IsBusy = false;
                    return;
                }

                var result = await response.Content.ReadFromJsonAsync<LoginResult>();
                AppState.Token = result!.Token;

                var user = new UserModel
                {
                    OperatorId = OperatorId,
                    FullName = result.FullName,
                    Initials = result.FullName.Length >= 2
                                    ? result.FullName.Substring(0, 2).ToUpper()
                                    : "??",
                    Role = SelectedRole,
                    Shift = SelectedShift
                };

                App.LoggedInUser = user;

                var main = new MainWindow(
                    user,
                    App.ServiceProvider!.GetRequiredService<IWeighmentRepository>(),
                    App.ServiceProvider!.GetRequiredService<IZodiacService>(),
                    App.ServiceProvider!.GetRequiredService<ITOSRepository>()
                );

                System.Windows.Application.Current.MainWindow = main;
                main.Show();

                foreach (System.Windows.Window w in System.Windows.Application.Current.Windows)
                    if (w is LoginWindow lw) { lw.Close(); break; }
            }
            catch (Exception ex)
            {
                ErrorMessage = $"{ex.GetType().Name}: {ex.Message} | {ex.InnerException?.Message}";
            }
            finally
            {
                IsBusy = false;
            }

        }


        private static string BuildFullName(string id) => id switch
        {
            "admin"      => "Karim Oussad",
            "commercial" => "Sara Benali",
            _            => "Operator User"
        };

        private static string BuildInitials(string id) => id switch
        {
            "admin"      => "KO",
            "commercial" => "SB",
            "operator"   => "OP"
        };
    }

    public class ShiftItem
    {
        public Shift  Value   { get; set; }
        public string Display { get; set; } = string.Empty;
    }
    public static class SessionStore
    {
        public static string? Token { get; set; }
        public static string? Username { get; set; }
    }
}
