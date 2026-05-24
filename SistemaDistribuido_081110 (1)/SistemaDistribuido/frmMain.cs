using SistemaDistribuido;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace SistemaDistribuido
{
    public partial class frmMain : Form
    {
        private DataGridView dgvProdutos;
        private ComboBox cmbOrigem, cmbDestino;
        private NumericUpDown nudQuantidade;
        private Button btnTransferir, btnRefresh, btnRelatorio, btnDemoIsolamento;
        private Label lblStatus;

        public frmMain()
        {
            InitializeComponent();
            CarregarProdutos();
        }

        private void InitializeComponent()
        {
            this.Text = "Sistema Distribuído de Vendas - Transferência de Stock";
            this.Size = new Size(900, 550);
            this.StartPosition = FormStartPosition.CenterScreen;

            // DataGridView
            dgvProdutos = new DataGridView
            {
                Location = new Point(20, 20),
                Size = new Size(850, 250),
                AllowUserToAddRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            // Labels e controles de transferência
            Label lblOrigem = new Label { Text = "Produto Origem:", Location = new Point(20, 290), Size = new Size(100, 23) };
            cmbOrigem = new ComboBox { Location = new Point(130, 287), Size = new Size(200, 23), DropDownStyle = ComboBoxStyle.DropDownList };

            Label lblDestino = new Label { Text = "Produto Destino:", Location = new Point(350, 290), Size = new Size(100, 23) };
            cmbDestino = new ComboBox { Location = new Point(460, 287), Size = new Size(200, 23), DropDownStyle = ComboBoxStyle.DropDownList };

            Label lblQtd = new Label { Text = "Quantidade:", Location = new Point(20, 330), Size = new Size(80, 23) };
            nudQuantidade = new NumericUpDown { Location = new Point(130, 327), Size = new Size(100, 23), Minimum = 1, Maximum = 10000 };

            btnTransferir = new Button { Text = "Transferir Stock (Transacção)", Location = new Point(260, 325), Size = new Size(180, 30), BackColor = Color.LightGreen };
            btnRefresh = new Button { Text = "Actualizar Lista", Location = new Point(460, 325), Size = new Size(120, 30) };
            btnRelatorio = new Button { Text = "Ver Relatório", Location = new Point(600, 325), Size = new Size(120, 30) };
            btnDemoIsolamento = new Button { Text = "Demonstrar Isolamento", Location = new Point(740, 325), Size = new Size(130, 30) };

            lblStatus = new Label { Text = "Pronto.", Location = new Point(20, 370), Size = new Size(850, 40), ForeColor = Color.Blue };

            // Adicionar controles
            Controls.Add(dgvProdutos);
            Controls.Add(lblOrigem); Controls.Add(cmbOrigem);
            Controls.Add(lblDestino); Controls.Add(cmbDestino);
            Controls.Add(lblQtd); Controls.Add(nudQuantidade);
            Controls.Add(btnTransferir); Controls.Add(btnRefresh);
            Controls.Add(btnRelatorio); Controls.Add(btnDemoIsolamento);
            Controls.Add(lblStatus);

            // Eventos
            btnTransferir.Click += BtnTransferir_Click;
            btnRefresh.Click += (s, e) => CarregarProdutos();
            btnRelatorio.Click += (s, e) => new frmRelatorio().ShowDialog();
            btnDemoIsolamento.Click += (s, e) => new frmDemonstracaoIsolamento().ShowDialog();
        }

        private void CarregarProdutos()
        {
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    string query = "SELECT ProdutoID, NomeProduto, Descricao, Preco, Stock FROM Produtos ORDER BY NomeProduto";
                    Microsoft.Data.SqlClient.SqlDataAdapter da = new Microsoft.Data.SqlClient.SqlDataAdapter(query, conn);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dgvProdutos.DataSource = dt;

                    // Preencher comboboxes
                    var lista = dt.AsEnumerable().Select(r => new
                    {
                        ProdutoID = r.Field<int>("ProdutoID"),
                        Display = $"{r.Field<int>("ProdutoID")} - {r.Field<string>("NomeProduto")} (Stock: {r.Field<int>("Stock")})"
                    }).ToList();

                    cmbOrigem.DataSource = lista.ToList();
                    cmbOrigem.DisplayMember = "Display";
                    cmbOrigem.ValueMember = "ProdutoID";

                    cmbDestino.DataSource = lista.ToList();
                    cmbDestino.DisplayMember = "Display";
                    cmbDestino.ValueMember = "ProdutoID";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao carregar produtos: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BtnTransferir_Click(object sender, EventArgs e)
        {
            if (cmbOrigem.SelectedValue == null || cmbDestino.SelectedValue == null)
            {
                MessageBox.Show("Seleccione produto de origem e destino.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int produtoOrigemID = (int)cmbOrigem.SelectedValue;
            int produtoDestinoID = (int)cmbDestino.SelectedValue;

            if (produtoOrigemID == produtoDestinoID)
            {
                MessageBox.Show("Os produtos de origem e destino devem ser diferentes.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int quantidade = (int)nudQuantidade.Value;

            // Executar transferência com transacção explícita
            using (var conn = DatabaseHelper.GetConnection())
            {
                conn.Open();
                Microsoft.Data.SqlClient.SqlTransaction transaction = conn.BeginTransaction();
                string utilizador = Environment.UserName + " / " + Environment.MachineName;

                try
                {
                    // 1. Verificar stock suficiente (com lock para consistência)
                    string sqlStock = "SELECT Stock FROM Produtos WITH (UPDLOCK, ROWLOCK) WHERE ProdutoID = @OrigemID";
                    using (var cmdStock = new Microsoft.Data.SqlClient.SqlCommand(sqlStock, conn, transaction))
                    {
                        cmdStock.Parameters.AddWithValue("@OrigemID", produtoOrigemID);
                        int stockAtual = (int)cmdStock.ExecuteScalar();
                        if (stockAtual < quantidade)
                        {
                            throw new Exception($"Stock insuficiente. Stock actual: {stockAtual}, pretendido: {quantidade}");
                        }
                    }

                    // 2. Reduzir stock origem
                    string sqlUpdateOrigem = "UPDATE Produtos SET Stock = Stock - @Qtd WHERE ProdutoID = @OrigemID";
                    using (var cmdUpdOrig = new Microsoft.Data.SqlClient.SqlCommand(sqlUpdateOrigem, conn, transaction))
                    {
                        cmdUpdOrig.Parameters.AddWithValue("@Qtd", quantidade);
                        cmdUpdOrig.Parameters.AddWithValue("@OrigemID", produtoOrigemID);
                        cmdUpdOrig.ExecuteNonQuery();
                    }

                    // 3. Aumentar stock destino
                    string sqlUpdateDestino = "UPDATE Produtos SET Stock = Stock + @Qtd WHERE ProdutoID = @DestinoID";
                    using (var cmdUpdDest = new Microsoft.Data.SqlClient.SqlCommand(sqlUpdateDestino, conn, transaction))
                    {
                        cmdUpdDest.Parameters.AddWithValue("@Qtd", quantidade);
                        cmdUpdDest.Parameters.AddWithValue("@DestinoID", produtoDestinoID);
                        cmdUpdDest.ExecuteNonQuery();
                    }

                    // 4. Registar log de sucesso
                    string sqlLog = @"INSERT INTO TransferLog (ProdutoOrigemID, ProdutoDestinoID, Quantidade, DataHora, Utilizador, Estado)
                                      VALUES (@OrigemID, @DestinoID, @Qtd, GETDATE(), @Utilizador, 'Sucesso')";
                    using (var cmdLog = new Microsoft.Data.SqlClient.SqlCommand(sqlLog, conn, transaction))
                    {
                        cmdLog.Parameters.AddWithValue("@OrigemID", produtoOrigemID);
                        cmdLog.Parameters.AddWithValue("@DestinoID", produtoDestinoID);
                        cmdLog.Parameters.AddWithValue("@Qtd", quantidade);
                        cmdLog.Parameters.AddWithValue("@Utilizador", utilizador);
                        cmdLog.ExecuteNonQuery();
                    }

                    // Confirmar transacção
                    transaction.Commit();
                    lblStatus.Text = $"Transferência de {quantidade} unidade(s) concluída com sucesso! (Utilizador: {utilizador})";
                    MessageBox.Show("Transferência efectuada com sucesso!", "Sucesso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    CarregarProdutos(); // actualizar grelha
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    lblStatus.Text = $"Falha na transferência: {ex.Message}";
                    MessageBox.Show($"Erro na transferência: {ex.Message}\nOperação desfeita (ROLLBACK).", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);

                    // Registar falha no log (fora da transacção, usando outra ligação)
                    RegistrarFalhaLog(produtoOrigemID, produtoDestinoID, quantidade, utilizador, ex.Message);
                }
                finally
                {
                    conn.Close();
                }
            }
        }

        private void RegistrarFalhaLog(int origemID, int destinoID, int qtd, string utilizador, string motivo)
        {
            try
            {
                using (var conn = DatabaseHelper.GetConnection())
                {
                    conn.Open();
                    string sql = @"INSERT INTO TransferLog (ProdutoOrigemID, ProdutoDestinoID, Quantidade, DataHora, Utilizador, Estado)
                                   VALUES (@OrigemID, @DestinoID, @Qtd, GETDATE(), @Utilizador, @Estado)";
                    using (var cmd = new Microsoft.Data.SqlClient.SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@OrigemID", origemID);
                        cmd.Parameters.AddWithValue("@DestinoID", destinoID);
                        cmd.Parameters.AddWithValue("@Qtd", qtd);
                        cmd.Parameters.AddWithValue("@Utilizador", utilizador);
                        cmd.Parameters.AddWithValue("@Estado", $"Falha: {motivo}");
                        cmd.ExecuteNonQuery();
                    }
                }
            }
            catch { /* log silencioso em caso de erro secundário */ }
        }
    }
}
