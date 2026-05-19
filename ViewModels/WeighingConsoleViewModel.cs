using Microsoft.AspNetCore.SignalR.Client;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using WeighBridge.Models;
using WeighBridge.ViewModels.Base;

namespace WeighBridge.ViewModels
{
    public class WeighingConsoleViewModel : BaseViewModel
    {
        // ── Fields ────────────────────────────────────────────────────────────
        private HubConnection? _hub;
        private double _liveWeight = 0.0;
        private string _stage = "EN ATTENTE";
        private string _status = "Connectez-vous au backend";
        private bool _isStable = false;
        private string _weighmentType = "Import";
        private string _vehicleNumber = string.Empty;
        private string _driverName = string.Empty;
        private string _containerNumber = string.Empty;
        private string _containerNumber2 = string.Empty;
        private string _material = string.Empty;
        private double _grossWeight = 0.0;
        private double _tareWeight = 0.0;
        private double _netWeight = 0.0;
        private double _grossWeightN1 = 0.0;
        private double _tareN1 = 0.0;
        private double _tareN2 = 0.0;
        private double _netWeightCtn1 = 0.0;
        private double _netWeightCtn2 = 0.0;
        private bool _isDual20Mode = false;
        private int _singleModeStep = 0;
        private int _dual20Step = 0;
        // ── Zodiac Authorization State ─────────────────────────────────────────
        private bool _isAuthorized = false;
        private bool _isCheckingAuth = false;
        private string _authStatus = string.Empty;
        private string _companyName = string.Empty;
        private string _bookingNumber = string.Empty;
        private string _containerType = string.Empty;
        private string _clientName = string.Empty;
        private double _zodiacTareWeight = 0.0;
        // Modèle de réponse Zodiac
        public class ZodiacAuthResponse
        {
            public bool IsAuthorized { get; set; }
            public string? Reason { get; set; }
            public string? DriverName { get; set; }
            public string? CompanyName { get; set; }
            public string? ContainerNumber { get; set; }
            public string? ContainerType { get; set; }
            public string? OperationType { get; set; }
            public string? ClientCode { get; set; }
            public string? ClientName { get; set; }
            public string? BookingNumber { get; set; }
            public double TareWeight { get; set; }
            public double MaxGrossWeight { get; set; }
        }
        public bool IsAuthorized
        {
            get => _isAuthorized;
            set { SetProperty(ref _isAuthorized, value); RefreshAllCommands(); }
        }
        public bool IsCheckingAuth
        {
            get => _isCheckingAuth;
            set { SetProperty(ref _isCheckingAuth, value); RefreshAllCommands(); }
        }
        public string AuthStatus { get => _authStatus; set => SetProperty(ref _authStatus, value); }
        public string CompanyName { get => _companyName; set => SetProperty(ref _companyName, value); }
        public string BookingNumber { get => _bookingNumber; set => SetProperty(ref _bookingNumber, value); }
        public string ContainerType { get => _containerType; set => SetProperty(ref _containerType, value); }
        public string ClientName { get => _clientName; set => SetProperty(ref _clientName, value); }
        public double ZodiacTareWeight { get => _zodiacTareWeight; set => SetProperty(ref _zodiacTareWeight, value); }

        // ── Properties ────────────────────────────────────────────────────────
        public double LiveWeight { get => _liveWeight; set => SetProperty(ref _liveWeight, value); }
        public string Stage { get => _stage; set => SetProperty(ref _stage, value); }
        public string Status { get => _status; set => SetProperty(ref _status, value); }
        public bool IsStable { get => _isStable; set { SetProperty(ref _isStable, value); RefreshAllCommands(); } }
        public string VehicleNumber { get => _vehicleNumber; set => SetProperty(ref _vehicleNumber, value); }
        public string DriverName { get => _driverName; set => SetProperty(ref _driverName, value); }
        public string ContainerNumber { get => _containerNumber; set => SetProperty(ref _containerNumber, value); }
        public string ContainerNumber2 { get => _containerNumber2; set => SetProperty(ref _containerNumber2, value); }
        public string Material { get => _material; set => SetProperty(ref _material, value); }
        public double GrossWeight { get => _grossWeight; set => SetProperty(ref _grossWeight, value); }
        public double TareWeight { get => _tareWeight; set => SetProperty(ref _tareWeight, value); }
        public double NetWeight { get => _netWeight; set => SetProperty(ref _netWeight, value); }
        public double GrossWeightN1 { get => _grossWeightN1; set => SetProperty(ref _grossWeightN1, value); }
        public double TareN1 { get => _tareN1; set => SetProperty(ref _tareN1, value); }
        public double TareN2 { get => _tareN2; set => SetProperty(ref _tareN2, value); }
        public double NetWeightCtn1 { get => _netWeightCtn1; set => SetProperty(ref _netWeightCtn1, value); }
        public double NetWeightCtn2 { get => _netWeightCtn2; set => SetProperty(ref _netWeightCtn2, value); }
        public bool IsDual20Mode { get => _isDual20Mode; set { SetProperty(ref _isDual20Mode, value); OnPropertyChanged(nameof(IsSingleMode)); RefreshAllCommands(); } }
        public bool IsSingleMode => !_isDual20Mode;

        public int SingleModeStep
        {
            get => _singleModeStep;
            set { SetProperty(ref _singleModeStep, value); OnPropertyChanged(nameof(SingleModeStageLabel)); RefreshAllCommands(); }
        }

        public int Dual20Step
        {
            get => _dual20Step;
            set { SetProperty(ref _dual20Step, value); OnPropertyChanged(nameof(Dual20StageLabel)); RefreshAllCommands(); }
        }

        public string SingleModeStageLabel => _singleModeStep switch
        {
            1 => "POIDS BRUT",
            2 => "TARE",
            3 => "TERMINÉ",
            _ => "EN ATTENTE"
        };

        public string Dual20StageLabel => _dual20Step switch
        {
            1 => "POIDS BRUT",
            2 => "TARE N1",
            3 => "TARE N2",
            4 => "TERMINÉ",
            _ => "EN ATTENTE"
        };

        public List<string> WeighmentTypes { get; } = new() { "Import", "Export" };

        public string WeighmentType
        {
            get => _weighmentType;
            set { SetProperty(ref _weighmentType, value); RefreshAllCommands(); }
        }

        // ── Commands ──────────────────────────────────────────────────────────
        public RelayCommand

            ConfirmSingleModeCommand { get; }
        public RelayCommand ConfirmDual20Command { get; }
        public RelayCommand ToggleModeCommand { get; }
        public RelayCommand ResetSingleModeCommand { get; }
        public RelayCommand ResetDual20Command { get; }
        public RelayCommand PrintImportTicketCommand { get; }
        public RelayCommand PrintVGMCommand { get; }
        public RelayCommand CheckAuthorizationCommand { get; }
        public RelayCommand StartSingleModeCommand { get; }
        public RelayCommand StartDual20Command { get; }

        // ── Constructor ───────────────────────────────────────────────────────
        public WeighingConsoleViewModel()


        {
            StartSingleModeCommand = new RelayCommand(
    _ => StartSingleMode(),
    _ => {
        var can = IsSingleMode && IsAuthorized && _singleModeStep == 0;
        System.Diagnostics.Debug.WriteLine($"[CAN EXECUTE] IsSingleMode={IsSingleMode} IsAuthorized={IsAuthorized} Step={_singleModeStep} → {can}");
        return can;
    });

            StartDual20Command = new RelayCommand(
                _ => StartDual20(),
                _ => IsDual20Mode && IsAuthorized && _dual20Step == 0);


            ConfirmSingleModeCommand = new RelayCommand(
      async _ => await ConfirmSingleModeAsync(),
      _ => IsSingleMode && _isStable && _singleModeStep < 3 && IsAuthorized);


            ConfirmDual20Command = new RelayCommand(
     async _ => await ConfirmDual20Async(),
     _ => IsDual20Mode && _isStable && _dual20Step < 4  && IsAuthorized );

            ToggleModeCommand = new RelayCommand(p => IsDual20Mode = (string)p! == "Dual20");
            ResetSingleModeCommand = new RelayCommand(_ => ResetSingleMode());
            ResetDual20Command = new RelayCommand(_ => ResetDual20());

            PrintImportTicketCommand = new RelayCommand(
                _ => PrintTicket("Import"), _ => WeighmentType == "Import");
            PrintVGMCommand = new RelayCommand(
                _ => PrintTicket("Export"), _ => WeighmentType == "Export");

            _ = ConnectSignalRAsync();
            CheckAuthorizationCommand = new RelayCommand(
    async _ => await CheckAuthorizationAsync(),
    _ => !string.IsNullOrWhiteSpace(VehicleNumber) && !IsCheckingAuth
);
        }


        // ── SignalR ───────────────────────────────────────────────────────────
        private async Task ConnectSignalRAsync()
        {
            try
            {
               
              

                _hub = new HubConnectionBuilder()
                    .WithUrl("http://localhost:5101/hubs/weighing", options =>
                    {
                        options.AccessTokenProvider = () =>
                            Task.FromResult<string?>(AppState.Token);
                    })
                    .WithAutomaticReconnect()
                    .Build();

                // ✅ APRÈS (ce que tu mets)
                _hub.On<double, bool>("WeightUpdated", (weight, stable) =>
                {
                    System.Windows.Application.Current.Dispatcher.Invoke(() =>
                    {
                        LiveWeight = Math.Round(weight / 1000.0, 2);
                        IsStable = stable;
                        Status = stable ? "Stabilisé — appuyez sur Confirmer" : "Pesée en cours…";
                    });
                });

                await _hub.StartAsync();
                Status = "Connecté — prêt";
            }
            catch (Exception ex)
            {
                System.Windows.MessageBox.Show(ex.Message, "Erreur SignalR");
                Status = "⚠ Backend inaccessible";
            }
        }
        //---------------start weighing 
        private void StartSingleMode()
        {
            System.Diagnostics.Debug.WriteLine($"[START] IsAuthorized={IsAuthorized} Step={_singleModeStep}");
            SingleModeStep = 1;
            Stage = "POIDS BRUT";
            Status = "Pesée en cours — attendez la stabilisation…";
            _ = RequestNewWeighingAsync();
        }

        private void StartDual20()
        {
            Dual20Step = 1;
            Stage = "POIDS BRUT";
            Status = "Pesée en cours…";
            _ = RequestNewWeighingAsync();
        }
        private async Task RequestTareAsync()
        {
            try
            {
                using var http = new HttpClient();
                http.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", AppState.Token);
                await http.PostAsync("http://localhost:5101/api/weighing/start-tare", null);
            }
            catch { }
        }

        // ── Confirm Single ────────────────────────────────────────────────────
        private async Task ConfirmSingleModeAsync()
{
    switch (_singleModeStep)
    {
        case 1: // Confirmer poids BRUT
            GrossWeight = LiveWeight;
            Status = $"Brut : {GrossWeight:F2} t — ramenez le camion vide pour la tare";
            Stage = "TARE";
            SingleModeStep = 2;
                    await RequestTareAsync(); // redémarre simulateur en mode tare
                    break;

        case 2: // Confirmer TARE
            TareWeight = LiveWeight;
            NetWeight = Math.Round(Math.Abs(GrossWeight - TareWeight), 2);
            Stage = "TERMINÉ";
            Status = $"✔ Net : {NetWeight:F2} t — opération terminée";
            SingleModeStep = 3;
            await _weightReader_Reset(); // stop le simulateur
            await SaveToBackendAsync();
            break;
    }
}

// Helper pour reset depuis le ViewModel
private async Task _weightReader_Reset()
{
    try
    {
        using var http = new HttpClient();
        http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", AppState.Token);
        await http.PostAsync("http://localhost:5101/api/weighing/reset-scale", null);
    }
    catch { }
}

        // ── Confirm Dual 20' ─────────────────────────────────────────────────
        private async Task ConfirmDual20Async()
        {
            if (_dual20Step == 0) Dual20Step = 1;

            switch (_dual20Step)
            {
                case 1:
                    GrossWeightN1 = LiveWeight;
                    Status = $"Brut : {GrossWeightN1:F2} t — déchargez CTN1, remontez";
                    Dual20Step = 2;
                    break;

                case 2:
                    TareN1 = LiveWeight;
                    NetWeightCtn1 = Math.Round(Math.Abs(GrossWeightN1 - TareN1), 2);
                    Status = $"CTN1 net : {NetWeightCtn1:F2} t — déchargez CTN2, remontez vide";
                    Dual20Step = 3;
                    break;

                case 3:
                    TareN2 = LiveWeight;
                    GrossWeight = GrossWeightN1;
                    TareWeight = TareN2;
                    NetWeightCtn2 = Math.Round(Math.Abs(TareN1 - TareN2), 2);
                    Stage = "TERMINÉ";
                    Status = $"CTN1 : {NetWeightCtn1:F2} t | CTN2 : {NetWeightCtn2:F2} t ✓";
                    Dual20Step = 4;
                    _ = SaveToBackendAsync();
                    break;
            }

        }
        // ── Zodiac Authorization Check ────────────────────────────────────────
        private async Task CheckAuthorizationAsync()
        {
            IsCheckingAuth = true;
            IsAuthorized = false;
            AuthStatus = "Vérification en cours…";

            try
            {
                using var http = new HttpClient();
                http.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", AppState.Token);

                var response = await http.GetAsync(
                    $"http://localhost:5101/api/weighing/check-authorization?plate={VehicleNumber}");

                var json = await response.Content.ReadFromJsonAsync<ZodiacAuthResponse>();

                if (json == null || !json.IsAuthorized)
                {
                    //  NON AUTORISÉ
                    IsAuthorized = false;
                    AuthStatus = json?.Reason ?? "Camion non autorisé";
                    IsAuthStatusVisible = true; 
                }
                else
                {
                    //  AUTORISÉ — remplissage automatique
                    IsAuthorized = true;
                    AuthStatus = "Autorisé par Zodiac";
                    IsAuthStatusVisible = true; 

                    DriverName = json.DriverName ?? string.Empty;
                    CompanyName = json.CompanyName ?? string.Empty;
                    ContainerNumber = json.ContainerNumber ?? string.Empty;
                    ContainerType = json.ContainerType ?? string.Empty;
                    WeighmentType = json.OperationType ?? "Import";
                    ClientName = json.ClientName ?? string.Empty;
                    BookingNumber = json.BookingNumber ?? string.Empty;
                    ZodiacTareWeight = json.TareWeight;
                }
            }
            catch (Exception ex)
            {
                IsAuthorized = false;
                AuthStatus = $"Erreur réseau : {ex.Message}";
                IsAuthStatusVisible = true;

            }

            finally
            {
                IsCheckingAuth = false;
            }
        }

        // ── Reset global (ajoute au ResetSingleMode et ResetDual20 existants) ──
        private void ResetAuthorization()
        {
            IsAuthorized = false;
            AuthStatus = string.Empty;
            VehicleNumber = string.Empty;
            DriverName = string.Empty;
            CompanyName = string.Empty;
            ContainerNumber = string.Empty;
            ContainerType = string.Empty;
            ClientName = string.Empty;
            BookingNumber = string.Empty;
            ZodiacTareWeight = 0;
            WeighmentType = "Import";
            IsAuthStatusVisible = false;

        }

        // ── Reset ─────────────────────────────────────────────────────────────
        public void ResetSingleMode()
        {
            ResetAuthorization(); // ← AJOUTE en premier
            SingleModeStep = 0;
            GrossWeight = 0; TareWeight = 0; NetWeight = 0;
            LiveWeight = 0; IsStable = false;
            Stage = "EN ATTENTE";
            Status = "Prêt — placez le camion sur le pont";
        }

        public void ResetDual20()
        {
            ResetAuthorization();
            Dual20Step = 0;
            GrossWeightN1 = 0; TareN1 = 0; TareN2 = 0;
            NetWeightCtn1 = 0; NetWeightCtn2 = 0;
            GrossWeight = 0; TareWeight = 0;
            ContainerNumber2 = string.Empty;
            LiveWeight = 0; IsStable = false;
            Stage = "EN ATTENTE";
            Status = "Prêt — placez le camion sur le pont";
        }
       

        // ── Save to backend ───────────────────────────────────────────────────
        private async Task SaveToBackendAsync()
        {
            try
            {
                using var http = new HttpClient();
                http.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", AppState.Token);

                var payload = new
                {
                    plateNumber = VehicleNumber,
                    driverName = DriverName,
                    operationType = WeighmentType,
                    containerNumber = ContainerNumber,
                    containerNumber2 = ContainerNumber2,
                    containerType = ContainerType,
                    material = Material,
                    companyName = CompanyName,
                    clientName = ClientName,
                    bookingNumber = BookingNumber,
                    grossWeight = GrossWeight * 1000,
                    tareWeight = TareWeight * 1000,
                    grossWeightN1 = GrossWeightN1 * 1000,
                    tareN1 = TareN1 * 1000,
                    tareN2 = TareN2 * 1000,
                    netWeightCtn1 = NetWeightCtn1 * 1000,
                    netWeightCtn2 = NetWeightCtn2 * 1000,
                    isDualContainer = IsDual20Mode
                };

                var response = await http.PostAsJsonAsync(
                    "http://localhost:5101/api/weighing/complete", payload);

                Status += response.IsSuccessStatusCode ? " — Sauvegardé ✓" : " — Erreur sauvegarde ✗";
            }
            catch
            {
                Status += " — Backend inaccessible ✗";
            }
        }
        // Ajoute une méthode pour demander au backend de reset le simulateur
        // Démarre pesée brut
        private async Task RequestNewWeighingAsync()
        {
            try
            {
                using var http = new HttpClient();
                http.DefaultRequestHeaders.Authorization =
                    new AuthenticationHeaderValue("Bearer", AppState.Token);
                await http.PostAsync("http://localhost:5101/api/weighing/start-gross", null);
            }
            catch { }
        }



        // ── Print ─────────────────────────────────────────────────────────────
        private void PrintTicket(string type)
        {
            System.Windows.MessageBox.Show(
                $"Ticket {type} — Conteneur : {ContainerNumber}\n" +
                $"Véhicule : {VehicleNumber}\n" +
                $"Brut : {GrossWeight:F2} t | Tare : {TareWeight:F2} t | Net : {NetWeight:F2} t",
                $"Print {type} Ticket");
        }

        // ── Helpers ───────────────────────────────────────────────────────────
        private void RefreshAllCommands()
        {
            StartSingleModeCommand?.RaiseCanExecuteChanged();
            StartDual20Command?.RaiseCanExecuteChanged();
            ConfirmSingleModeCommand?.RaiseCanExecuteChanged();
            ConfirmDual20Command?.RaiseCanExecuteChanged();
            CheckAuthorizationCommand?.RaiseCanExecuteChanged(); 

        }
        private bool _isAuthStatusVisible = false;
        public bool IsAuthStatusVisible
        {
            get => _isAuthStatusVisible;
            set => SetProperty(ref _isAuthStatusVisible, value);
        }
    }


}