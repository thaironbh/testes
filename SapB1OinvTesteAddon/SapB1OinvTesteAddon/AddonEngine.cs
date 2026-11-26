using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using SAPbobsCOM;
using SAPbouiCOM;

namespace SapB1OinvTesteAddon
{
    internal sealed class AddonEngine : IDisposable
    {
        private SAPbouiCOM.Application _uiApp;
        private SAPbobsCOM.Company _diCompany;
        private bool _ownsDiConnection;
        private bool _disposed;

        public void Start(string connectionString)
        {
            ConnectUiApi(connectionString);
            ApplyLightweightEventFilter();
            _uiApp.AppEvent += OnAppEvent;
            ConnectDiApiSso();
            EnsureMetadataSafely();
        }

        private void ConnectUiApi(string connectionString)
        {
            SboGuiApi sboGuiApi = null;
            try
            {
                sboGuiApi = new SboGuiApi();
                sboGuiApi.Connect(connectionString);
                _uiApp = sboGuiApi.GetApplication(-1);
                Logger.Info($"UI API conectada. Empresa: {_uiApp.Company.Name} | DB: {_uiApp.Company.DatabaseName}");
            }
            finally
            {
                if (sboGuiApi != null && Marshal.IsComObject(sboGuiApi)) Marshal.FinalReleaseComObject(sboGuiApi);
            }
        }

        private void ApplyLightweightEventFilter()
        {
            EventFilters emptyFilters = null;
            try
            {
                emptyFilters = new EventFilters();
                _uiApp.SetFilter(emptyFilters);
            }
            finally
            {
                if (emptyFilters != null && Marshal.IsComObject(emptyFilters)) Marshal.FinalReleaseComObject(emptyFilters);
            }
        }

        private void ConnectDiApiSso()
        {
            try
            {
                _diCompany = (SAPbobsCOM.Company)_uiApp.Company.GetDICompany();
                if (_diCompany != null && _diCompany.Connected)
                {
                    _ownsDiConnection = false;
                    return;
                }
            }
            catch (Exception ex)
            {
                Logger.Warn($"GetDICompany() falhou, usando fallback SSO: {ex.Message}");
            }

            var company = new SAPbobsCOM.Company();
            string cookie = company.GetContextCookie();
            string connContext = _uiApp.Company.GetConnectionContext(cookie);
            if (company.SetSboLoginContext(connContext) != 0)
                throw new InvalidOperationException("Falha em SetSboLoginContext.");
            if (company.Connect() != 0)
            {
                company.GetLastError(out int errCode, out string errMsg);
                throw new InvalidOperationException($"Falha ao conectar DI API ({errCode}): {errMsg}");
            }
            _diCompany = company;
            _ownsDiConnection = true;
        }

        private void EnsureMetadataSafely()
        {
            try { UdfInstaller.EnsureUdfExists(_diCompany, _uiApp); }
            catch (Exception ex)
            {
                Logger.Error("Erro ao verificar/criar UDF U_teste na OINV.", ex);
                try { _uiApp.StatusBar.SetText($"Add-on OINV Teste: erro ao criar U_teste (veja {Logger.FilePath}).", BoMessageTime.bmt_Medium, BoStatusBarMessageType.smt_Error); }
                catch { }
            }
        }

        private void OnAppEvent(BoAppEventTypes eventType)
        {
            if (eventType == BoAppEventTypes.aet_ShutDown ||
                eventType == BoAppEventTypes.aet_CompanyChanged ||
                eventType == BoAppEventTypes.aet_ServerTerminition)
            {
                Dispose();
                System.Windows.Forms.Application.Exit();
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            try { if (_uiApp != null) _uiApp.AppEvent -= OnAppEvent; } catch { }
            try
            {
                if (_diCompany != null)
                {
                    if (_ownsDiConnection && _diCompany.Connected) _diCompany.Disconnect();
                    if (Marshal.IsComObject(_diCompany)) Marshal.ReleaseComObject(_diCompany);
                }
            }
            catch { }
            finally { _diCompany = null; }
            try { if (_uiApp != null && Marshal.IsComObject(_uiApp)) Marshal.ReleaseComObject(_uiApp); }
            catch { }
            finally { _uiApp = null; }
        }
    }
}