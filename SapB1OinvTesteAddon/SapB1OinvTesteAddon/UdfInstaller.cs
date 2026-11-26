using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using SAPbobsCOM;
using SAPbouiCOM;

namespace SapB1OinvTesteAddon
{
    internal static class UdfInstaller
    {
        public const string TargetTableName = "OINV";
        public const string FieldName = "teste";
        public const string FieldDescription = "Teste";
        public const int FieldEditSize = 100;

        public static bool EnsureUdfExists(SAPbobsCOM.Company diCompany, SAPbouiCOM.Application uiApp)
        {
            if (diCompany == null || !diCompany.Connected)
                throw new InvalidOperationException("Conexão DI API não está ativa.");

            if (UdfExists(diCompany, TargetTableName, FieldName))
            {
                Logger.Info($"UDF U_{FieldName} já existe na tabela {TargetTableName}.");
                SetStatusBar(uiApp, $"Add-on OINV Teste: campo U_{FieldName} já existe em {TargetTableName}.", BoStatusBarMessageType.smt_Success);
                return false;
            }

            ForceComCleanup();
            SetStatusBar(uiApp, $"Add-on OINV Teste: criando campo U_{FieldName} em {TargetTableName}...", BoStatusBarMessageType.smt_Warning);
            CreateAlphaUdf(diCompany, TargetTableName, FieldName, FieldDescription, FieldEditSize);

            Logger.Info($"UDF U_{FieldName} criado com sucesso na tabela {TargetTableName}.");
            SetStatusBar(uiApp, $"Add-on OINV Teste: campo U_{FieldName} criado com sucesso em {TargetTableName}.", BoStatusBarMessageType.smt_Success);
            return true;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static bool UdfExists(SAPbobsCOM.Company diCompany, string tableName, string fieldName)
        {
            Recordset recordset = null;
            try
            {
                recordset = (Recordset)diCompany.GetBusinessObject(BoObjectTypes.BoRecordset);
                string safeTable = (tableName ?? "").Replace("'", "''");
                string safeField = (fieldName ?? "").Replace("'", "''");

                string query = diCompany.DbServerType == BoDataServerTypes.dst_HANADB
                    ? $"SELECT \"AliasID\" FROM \"CUFD\" WHERE \"TableID\" = '{safeTable}' AND UPPER(\"AliasID\") = UPPER('{safeField}')"
                    : $"SELECT AliasID FROM CUFD WHERE TableID = '{safeTable}' AND UPPER(AliasID) = UPPER('{safeField}')";

                recordset.DoQuery(query);
                return recordset.RecordCount > 0;
            }
            finally
            {
                ReleaseComObject(ref recordset);
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void CreateAlphaUdf(SAPbobsCOM.Company diCompany, string tableName, string fieldName, string description, int editSize)
        {
            UserFieldsMD userField = null;
            try
            {
                userField = (UserFieldsMD)diCompany.GetBusinessObject(BoObjectTypes.oUserFields);
                userField.TableName = tableName;
                userField.Name = fieldName;
                userField.Description = description;
                userField.Type = BoFieldTypes.db_Alpha;
                userField.SubType = BoFldSubTypes.st_None;
                userField.EditSize = editSize;

                int result = userField.Add();
                if (result != 0)
                {
                    diCompany.GetLastError(out int errCode, out string errMsg);
                    throw new InvalidOperationException($"Falha ao criar U_{fieldName} em {tableName}. DI API {errCode}: {errMsg}");
                }
            }
            finally
            {
                ReleaseComObject(ref userField);
                ForceComCleanup();
            }
        }

        private static void ReleaseComObject<T>(ref T comObject) where T : class
        {
            if (comObject == null) return;
            try { if (Marshal.IsComObject(comObject)) Marshal.FinalReleaseComObject(comObject); }
            catch { }
            finally { comObject = null; }
        }

        private static void ForceComCleanup()
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        private static void SetStatusBar(SAPbouiCOM.Application uiApp, string message, BoStatusBarMessageType messageType)
        {
            try { uiApp?.StatusBar?.SetText(message, BoMessageTime.bmt_Short, messageType); }
            catch { }
        }
    }
}