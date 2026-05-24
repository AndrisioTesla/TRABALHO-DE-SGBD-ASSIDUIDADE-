using SistemaDistribuido;
using System;
using System.Data.SqlClient;
using System.Threading.Tasks;
using System.Windows.Forms;
//using System.Data.SqlClient;
using Microsoft.Data.SqlClient;
using System.Data;
using System.IO;

namespace SistemaDistribuido
{
    public partial class frmDemonstracaoIsolamento : Form
    {
        private RichTextBox txtLog;
        private Button btnDirtyRead, btnReadCommitted;

        public frmDemonstracaoIsolamento()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Demonstração de Níveis de Isolamento";
            this.Size = new System.Drawing.Size(700, 450);
            this.StartPosition = FormStartPosition.CenterParent;

            Label lblExplicacao = new Label
            {
                Text = "Esta janela demonstra os conceitos de Leitura Suja (DIRTY READ) e READ COMMITTED.\n" +
                       "Clique nos botões e observe os resultados no log.",
                Location = new System.Drawing.Point(20, 20),
                Size = new System.Drawing.Size(650, 50)
            };

            btnDirtyRead = new Button { Text = "Simular Dirty Read (READ UNCOMMITTED)", Location = new System.Drawing.Point(20, 90), Size = new System.Drawing.Size(250, 40) };
            btnReadCommitted = new Button { Text = "Simular READ COMMITTED (bloqueio)", Location = new System.Drawing.Point(290, 90), Size = new System.Drawing.Size(250, 40) };

            txtLog = new RichTextBox
            {
                Location = new System.Drawing.Point(20, 150),
                Size = new System.Drawing.Size(650, 250),
                ReadOnly = true,
                Font = new System.Drawing.Font("Consolas", 9)
            };

            Controls.Add(lblExplicacao);
            Controls.Add(btnDirtyRead);
            Controls.Add(btnReadCommitted);
            Controls.Add(txtLog);

            btnDirtyRead.Click += BtnDirtyRead_Click;
            btnReadCommitted.Click += BtnReadCommitted_Click;
        }

        private async void BtnDirtyRead_Click(object sender, EventArgs e)
        {
            txtLog.Clear();
            txtLog.AppendText("=== DEMONSTRAÇÃO DE DIRTY READ (READ UNCOMMITTED) ===\n");
            txtLog.AppendText("1. A transacção A vai actualizar o stock do Produto 101 (reduzir 5) SEM COMMIT.\n");
            txtLog.AppendText("2. A transacção B vai ler o stock com READ UNCOMMITTED (verá o valor não confirmado).\n");
            txtLog.AppendText("3. A transacção A executa ROLLBACK, desfazendo a alteração.\n");
            txtLog.AppendText("4. A transacção B lê novamente e vê o stock original.\n\n");

            using (var connA = DatabaseHelper.GetConnection())
            {
                await connA.OpenAsync();
                Microsoft.Data.SqlClient.SqlTransaction transA = connA.BeginTransaction();

                // Actualizar sem commit
                string updateSql = "UPDATE Produtos SET Stock = Stock - 5 WHERE ProdutoID = 101";
                using (var cmdUpdate = new Microsoft.Data.SqlClient.SqlCommand(updateSql, connA, transA))
                {
                    await cmdUpdate.ExecuteNonQueryAsync();
                    txtLog.AppendText($"[Transacção A] Stock do Produto 101 reduzido em 5 unidades (ainda não COMMIT).\n");
                }

                // Ler com READ UNCOMMITTED (numa nova ligação)
                using (var connB = DatabaseHelper.GetConnection())
                {
                    await connB.OpenAsync();
                    string sqlReadUncommitted = "SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED; SELECT Stock FROM Produtos WHERE ProdutoID = 101";
                    using (var cmdRead = new Microsoft.Data.SqlClient.SqlCommand(sqlReadUncommitted, connB))
                    {
                        int stockLido = (int)await cmdRead.ExecuteScalarAsync();
                        txtLog.AppendText($"[Transacção B - Dirty Read] Leu stock = {stockLido} (valor não confirmado!)\n");
                    }
                }

                // Rollback da transacção A
                transA.Rollback();
                txtLog.AppendText("[Transacção A] ROLLBACK executado. A alteração foi desfeita.\n");

                // Ler novamente com READ COMMITTED (para confirmar)
                using (var connC = DatabaseHelper.GetConnection())
                {
                    await connC.OpenAsync();
                    string sqlCommitted = "SELECT Stock FROM Produtos WHERE ProdutoID = 101";
                    using (var cmd = new Microsoft.Data.SqlClient.SqlCommand(sqlCommitted, connC))
                    {
                        int stockFinal = (int)await cmd.ExecuteScalarAsync();
                        txtLog.AppendText($"[Leitura após ROLLBACK] Stock actual = {stockFinal} (valor real e confirmado).\n");
                    }
                }
            }
            txtLog.AppendText("\nConclusão: O Dirty Read permitiu ver dados temporários que nunca foram confirmados.");
        }

        private async void BtnReadCommitted_Click(object sender, EventArgs e)
        {
            txtLog.Clear();
            txtLog.AppendText("=== DEMONSTRAÇÃO DE READ COMMITTED (bloqueio) ===\n");
            txtLog.AppendText("1. Transacção A actualiza stock do Produto 101 (reduz 10) e mantém aberta.\n");
            txtLog.AppendText("2. Transacção B tenta ler o mesmo produto com READ COMMITTED - ficará bloqueada até A terminar.\n");
            txtLog.AppendText("3. Transacção A faz COMMIT.\n");
            txtLog.AppendText("4. Transacção B desbloqueia e lê o valor já confirmado.\n\n");

            using (var connA = DatabaseHelper.GetConnection())
            {
                await connA.OpenAsync();
                Microsoft.Data.SqlClient.SqlTransaction transA = connA.BeginTransaction();

                string updateSql = "UPDATE Produtos SET Stock = Stock - 10 WHERE ProdutoID = 101";
                using (var cmdUpdate = new Microsoft.Data.SqlClient.SqlCommand(updateSql, connA, transA))
                {
                    await cmdUpdate.ExecuteNonQueryAsync();
                    txtLog.AppendText("[Transacção A] Stock actualizado (ainda sem COMMIT).\n");
                }

                // Tentar ler com READ COMMITTED numa task separada
                var leituraTask = Task.Run(async () =>
                {
                    using (var connB = DatabaseHelper.GetConnection())
                    {
                        await connB.OpenAsync();
                        string sqlReadCommitted = "SET TRANSACTION ISOLATION LEVEL READ COMMITTED; SELECT Stock FROM Produtos WHERE ProdutoID = 101";
                        using (var cmdRead = new Microsoft.Data.SqlClient.SqlCommand(sqlReadCommitted, connB))
                        {
                            txtLog.AppendText("[Transacção B] A tentar ler... (bloqueada até A fazer COMMIT)\n");
                            int stockLido = (int)await cmdRead.ExecuteScalarAsync();
                            txtLog.AppendText($"[Transacção B] Leitura desbloqueada. Stock lido = {stockLido} (valor confirmado).\n");
                        }
                    }
                });

                await Task.Delay(3000); // Simular atraso antes do COMMIT
                transA.Commit();
                txtLog.AppendText("[Transacção A] COMMIT executado. A transacção B já pode ler.\n");

                await leituraTask;
            }
            txtLog.AppendText("\nConclusão: READ COMMITTED evita leituras sujas, bloqueando até o COMMIT.");
        }
    }
}
