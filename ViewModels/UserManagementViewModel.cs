using WeighBridge.Models;
using WeighBridge.ViewModels.Base;
using WeighBridge.Services;
using WeighBridge.Services.DTOs;
namespace WeighBridge.ViewModels
{
    public class UserManagementViewModel : BaseViewModel
    {
        private readonly IUserApiService _userApi;

        // ── User list ────────────────────────────────────────
        private List<UserModel> _users = new();
        public List<UserModel> Users
        {
            get => _users;
            set => SetProperty(ref _users, value);
        }

        // ── Selected user ─────────────────────────────────────
        private UserModel? _selectedUser;
        public UserModel? SelectedUser
        {
            get => _selectedUser;
            set
            {
                SetProperty(ref _selectedUser, value);
                if (value != null)
                {
                    LoadFormFrom(value);
                    IsFormVisible = true;
                }
            }
        }

        // ── Form fields ───────────────────────────────────────
        private string _formOperatorId = string.Empty;
        private string _formFullName = string.Empty;
        private string _formPassword = string.Empty;
        private UserRole _formRole = UserRole.Agent;
        private bool _formIsActive = true;
        private string? _message;
        private bool _isLoading = false;


        public string FormOperatorId { get => _formOperatorId; set => SetProperty(ref _formOperatorId, value); }
        public string FormFullName { get => _formFullName; set => SetProperty(ref _formFullName, value); }
        public string FormPassword { get => _formPassword; set => SetProperty(ref _formPassword, value); }
        public UserRole FormRole { get => _formRole; set => SetProperty(ref _formRole, value); }
        public bool FormIsActive { get => _formIsActive; set => SetProperty(ref _formIsActive, value); }
        public bool IsLoading { get => _isLoading; set => SetProperty(ref _isLoading, value); }

        public string? Message
        {
            get => _message;
            set { SetProperty(ref _message, value); OnPropertyChanged(nameof(HasMessage)); }
        }
        public bool HasMessage => !string.IsNullOrEmpty(_message);
        public int ActiveCount => Users.Count(u => u.IsActive);
        public int AdminCount => Users.Count(u => u.Role == UserRole.Administrateur);

        public event Action? RequestClearPassword;

        private bool _isFormVisible = false;
        public bool IsFormVisible
        {
            get => _isFormVisible;
            set => SetProperty(ref _isFormVisible, value);
        }

        public List<UserRole> Roles { get; } = new()
        {
            UserRole.Agent,
            UserRole.Commercial,
            UserRole.Administrateur
        };

        // ── Commands ──────────────────────────────────────────
        public RelayCommand SaveUserCommand { get; }
        public RelayCommand DeactivateCommand { get; }
        public RelayCommand ResetPasswordCommand { get; }
        public RelayCommand NewUserCommand { get; }

        // ── Constructor ───────────────────────────────────────
        public UserManagementViewModel(IUserApiService userApi)
        {
            _userApi = userApi;

            SaveUserCommand = new RelayCommand(
                _ => _ = SaveUserAsync(),
                _ => !string.IsNullOrWhiteSpace(FormFullName)
                  && !string.IsNullOrWhiteSpace(FormOperatorId)
                  && (SelectedUser != null || !string.IsNullOrWhiteSpace(FormPassword)));

            DeactivateCommand = new RelayCommand(_ => _ = ToggleActiveAsync(), _ => SelectedUser != null);
            ResetPasswordCommand = new RelayCommand(_ => _ = ResetPasswordAsync(), _ => SelectedUser != null);
            NewUserCommand = new RelayCommand(_ => { ClearForm(); IsFormVisible = true; });

            // Charger les vrais utilisateurs au démarrage
            _ = LoadUsersAsync();
        }

        // ── Load ──────────────────────────────────────────────
        private async Task LoadUsersAsync()
        {
            IsLoading = true;
            Message = null;

            try
            {
                var dtos = await _userApi.GetAllUsersAsync();

                Users = dtos.Select(u => new UserModel
                {
                    OperatorId = u.UserName,
                    FullName = u.FullName,
                    Initials = GetInitials(u.FullName),
                    Role = ParseRole(u.Role),
                    IsActive = u.IsActive,
                    WeighbridgeId = u.WeighBridgeId,
                    // Shift n'est pas encore dans AppUserDto — on met Morning par défaut
                    Shift = Shift.Morning
                }).ToList();

                OnPropertyChanged(nameof(ActiveCount));
                OnPropertyChanged(nameof(AdminCount));
            }
            catch (Exception ex)
            {
                // Si le backend ne tourne pas, on tombe sur les mocks
                Message = $"Backend non disponible — données locales. ({ex.Message})";
                LoadMockUsers();
            }
            finally
            {
                IsLoading = false;
            }
        }

        // ── Save ──────────────────────────────────────────────
        private async Task SaveUserAsync()
        {
            IsLoading = true;

            try
            {
                if (SelectedUser != null)
                {
                    // EDIT — pas encore d'endpoint update, on fait local pour l'instant
                    SelectedUser.FullName = FormFullName;
                    SelectedUser.Role = FormRole;
                    SelectedUser.IsActive = FormIsActive;
                    OnPropertyChanged(nameof(Users));
                    Message = $"User '{FormFullName}' updated.";
                }
                else
                {
                    // CREATE — appel réel
                    var dto = new CreateAppUserDto
                    {
                        OperatorId = FormOperatorId,
                        FullName = FormFullName,
                        Password = FormPassword,
                        Role = FormRole.ToString(),
                        IsActive = FormIsActive,
                        WeighBridgeId = "WB-01"
                    };

                    var success = await _userApi.CreateUserAsync(dto);
                    if (success)
                    {
                        Message = $"User '{FormFullName}' créé avec succès.";
                        ClearForm();
                        await LoadUsersAsync();
                        OnPropertyChanged(nameof(Users));
                        OnPropertyChanged(nameof(ActiveCount));
                        OnPropertyChanged(nameof(AdminCount));
                    }
                    else
                    {
                        Message = "❌ Backend non accessible sur http://localhost:5101 — assurez-vous que le serveur est en cours d'exécution.";
                        return;
                    }
                }

                ClearForm();
                OnPropertyChanged(nameof(ActiveCount));
                OnPropertyChanged(nameof(AdminCount));
            }
            catch (Exception ex)
            {
                Message = $"Erreur réseau : {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        // ── Toggle active ─────────────────────────────────────
        private async Task ToggleActiveAsync()
        {
            if (SelectedUser is null) return;

            try
            {
                var success = await _userApi.ToggleActiveAsync(SelectedUser.OperatorId);

                if (success)
                {
                    SelectedUser.IsActive = !SelectedUser.IsActive;
                    Message = $"'{SelectedUser.FullName}' {(SelectedUser.IsActive ? "activé" : "désactivé")}.";
                    OnPropertyChanged(nameof(Users));
                    OnPropertyChanged(nameof(ActiveCount));
                }
                else
                {
                    Message = "Erreur lors du changement de statut.";
                }
            }
            catch (Exception ex)
            {
                Message = $"Erreur réseau : {ex.Message}";
            }
        }

        // ── Reset password ────────────────────────────────────
        private async Task ResetPasswordAsync()
        {
            if (SelectedUser is null || string.IsNullOrWhiteSpace(FormPassword)) return;

            try
            {
                var success = await _userApi.ResetPasswordAsync(SelectedUser.OperatorId, FormPassword);
                Message = success
                    ? $"Mot de passe réinitialisé pour '{SelectedUser.FullName}'."
                    : "Erreur lors de la réinitialisation.";
            }
            catch (Exception ex)
            {
                Message = $"Erreur réseau : {ex.Message}";
            }
        }

        // ── Helpers ───────────────────────────────────────────
        private static string GetInitials(string fullName)
        {
            var parts = fullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2)
                return $"{parts[0][0]}{parts[1][0]}".ToUpper();
            return fullName.Length >= 2 ? fullName[..2].ToUpper() : "??";
        }

        private static UserRole ParseRole(string role) => role switch
        {
            "Administrateur" => UserRole.Administrateur,
            "Commercial" => UserRole.Commercial,
            _ => UserRole.Agent
        };

        private void ClearForm()
        {
            SelectedUser = null;
            FormOperatorId = string.Empty;
            FormFullName = string.Empty;
            FormPassword = string.Empty;
            FormRole = UserRole.Agent;
            FormIsActive = true;
            Message = null;
            IsFormVisible = false;
            RequestClearPassword?.Invoke();
        }

        private void LoadFormFrom(UserModel u)
        {
            FormOperatorId = u.OperatorId;
            FormFullName = u.FullName;
            FormRole = u.Role;
            FormIsActive = u.IsActive;
            FormPassword = string.Empty;
        }

        // ── Fallback mock (si backend non disponible) ─────────
        private void LoadMockUsers()
        {
            _users = new List<UserModel>
            {
                new() { OperatorId = "admin",      FullName = "Karim Oussad",   Initials = "KO", Role = UserRole.Administrateur, Shift = Shift.Morning,   WeighbridgeId = "WB-01", IsActive = true  },
                new() { OperatorId = "commercial", FullName = "Sara Benali",    Initials = "SB", Role = UserRole.Commercial,     Shift = Shift.Afternoon, WeighbridgeId = "WB-01", IsActive = true  },
                new() { OperatorId = "operator",   FullName = "Ahmed Kaci",     Initials = "AK", Role = UserRole.Agent,          Shift = Shift.Morning,   WeighbridgeId = "WB-01", IsActive = true  },
                new() { OperatorId = "op002",      FullName = "Youcef Brahimi", Initials = "YB", Role = UserRole.Agent,          Shift = Shift.Night,     WeighbridgeId = "WB-02", IsActive = true  },
                new() { OperatorId = "op003",      FullName = "Nadia Mansouri", Initials = "NM", Role = UserRole.Agent,          Shift = Shift.Afternoon, WeighbridgeId = "WB-01", IsActive = false },
                new() { OperatorId = "com002",     FullName = "Riad Tlemçani",  Initials = "RT", Role = UserRole.Commercial,     Shift = Shift.Morning,   WeighbridgeId = "WB-02", IsActive = true  },
            };
            OnPropertyChanged(nameof(Users));
        }
    }
}