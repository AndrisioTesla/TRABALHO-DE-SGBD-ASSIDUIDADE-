using SistemaDistribuido;
using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Printing;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;

namespace SistemaDistribuido
{
    public partial class frmRelatorio : Form
    {
        private DataGridView dgvStock, dgvLog;
        private Button btnImprimir, btnFechar;
        private PrintDocument printDoc;

        public frmRelatorio()
        {
            InitializeComponent();
            CarregarDados();
        }

        private void InitializeComponent()
        {
            this.Text = "Relatório de Stock e Transferências";
            this.Size = new Size(950, 650);
            this.StartPosition = FormStartPosition.CenterParent;

            Label lblStock = new Label { Text = "Stock Actual de Produtos:", Location = new Point(20, 20), Size = new Size(200, 25), Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            dgvStock = new DataGridView
            {
                Location = new Point(20, 50),
                Size = new Size(900, 200),
                AllowUserToAddRows = false,
                ReadOnly = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            Label lblLog = new Label { Text = "Histórico de Transferências:", Location = new Point(20, 270), Size = new Size(200, 25), Font = new Font("Segoe UI", 10, FontStyle.Bold) };
            dgvLog = new DataGridView
            {
                Location = new Point(20, 300),
                Size = new Size(900, 250),
                AllowUserToAddRows = false,
                ReadOnly = true,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            btnImprimir = new Button { Text = "Imprimir Relatório", Location = new Point(20, 570), Size = new Size(150, 35) };
            btnFechar = new Button { Text = "Fechar", Location = new Point(180, 570), Size = new Size(100, 35) };

            Controls.Add(lblStock); Controls.Add(dgvStock);
            Controls.Add(lblLog); Controls.Add(dgvLog);
            Controls.Add(btnImprimir); Controls.Add(btnFechar);

            btnImprimir.Click += BtnImprimir_Click;
            btnFechar.Click += (s, e) => this.Close();

            // Configurar impressão
            printDoc = new PrintDocument();
            printDoc.PrintPage += PrintDoc_PrintPage;
        }

        private void CarregarDados()
        {
            using (var conn = DatabaseHelper.GetConnection())
            {
                // Stock actual
                string sqlStock = "SELECT ProdutoID, NomeProduto, Stock, Preco FROM Produtos ORDER BY NomeProduto";
                Microsoft.Data.SqlClient.SqlDataAdapter daStock = new Microsoft.Data.SqlClient.SqlDataAdapter(sqlStock, conn);
                DataTable dtStock = new DataTable();
                daStock.Fill(dtStock);
                dgvStock.DataSource = dtStock;

                // Histórico de transferências (últimos 100 registos)
                string sqlLog = @"SELECT TOP 100 LogID, ProdutoOrigemID, ProdutoDestinoID, Quantidade, 
                                         DataHora, Utilizador, Estado 
                                  FROM TransferLog ORDER BY DataHora DESC";
                Microsoft.Data.SqlClient.SqlDataAdapter daLog = new Microsoft.Data.SqlClient.SqlDataAdapter(sqlLog, conn);
                DataTable dtLog = new DataTable();
                daLog.Fill(dtLog);
                dgvLog.DataSource = dtLog;
            }
        }

        private void BtnImprimir_Click(object sender, EventArgs e)
        {
            PrintPreviewDialog preview = new PrintPreviewDialog();
            preview.Document = printDoc;
            preview.ShowDialog(this);
        }

        private void PrintDoc_PrintPage(object sender, PrintPageEventArgs e)
        {
            Font titleFont = new Font("Arial", 16, FontStyle.Bold);
            Font subFont = new Font("Arial", 12, FontStyle.Bold);
            Font regularFont = new Font("Arial", 10);
            int y = 40;

            e.Graphics.DrawString("Relatório de Stock e Transferências", titleFont, Brushes.Black, 100, y);
            y += 40;
            e.Graphics.DrawString($"Data de emissão: {DateTime.Now:dd/MM/yyyy HH:mm:ss}", regularFont, Brushes.Black, 40, y);
            y += 30;

            e.Graphics.DrawString("Stock Actual", subFont, Brushes.DarkBlue, 40, y);
            y += 25;

            // Desenhar tabela de stock manualmente (simplificado)
            int startY = y;
            e.Graphics.DrawString("ID", regularFont, Brushes.Black, 40, y);
            e.Graphics.DrawString("Produto", regularFont, Brushes.Black, 100, y);
            e.Graphics.DrawString("Stock", regularFont, Brushes.Black, 300, y);
            e.Graphics.DrawString("Preço (€)", regularFont, Brushes.Black, 400, y);
            y += 20;

            DataTable dtStock = (DataTable)dgvStock.DataSource;
            foreach (DataRow row in dtStock.Rows)
            {
                e.Graphics.DrawString(row["ProdutoID"].ToString(), regularFont, Brushes.Black, 40, y);
                e.Graphics.DrawString(row["NomeProduto"].ToString(), regularFont, Brushes.Black, 100, y);
                e.Graphics.DrawString(row["Stock"].ToString(), regularFont, Brushes.Black, 300, y);
                e.Graphics.DrawString(Convert.ToDecimal(row["Preco"]).ToString("0.00"), regularFont, Brushes.Black, 400, y);
                y += 20;
                if (y > 700) break; // prevenção para múltiplas páginas (simplificado)
            }

            y += 30;
            e.Graphics.DrawString("Histórico de Transferências", subFont, Brushes.DarkBlue, 40, y);
            y += 25;
            e.Graphics.DrawString("Data/Hora", regularFont, Brushes.Black, 40, y);
            e.Graphics.DrawString("Origem->Destino", regularFont, Brushes.Black, 180, y);
            e.Graphics.DrawString("Qtd", regularFont, Brushes.Black, 320, y);
            e.Graphics.DrawString("Estado", regularFont, Brushes.Black, 400, y);
            y += 20;

            DataTable dtLog = (DataTable)dgvLog.DataSource;
            foreach (DataRow row in dtLog.Rows)
            {
                string origemDestino = $"{row["ProdutoOrigemID"]} -> {row["ProdutoDestinoID"]}";
                e.Graphics.DrawString(Convert.ToDateTime(row["DataHora"]).ToString("dd/MM/yyyy HH:mm"), regularFont, Brushes.Black, 40, y);
                e.Graphics.DrawString(origemDestino, regularFont, Brushes.Black, 180, y);
                e.Graphics.DrawString(row["Quantidade"].ToString(), regularFont, Brushes.Black, 320, y);
                e.Graphics.DrawString(row["Estado"].ToString(), regularFont, Brushes.Black, 400, y);
                y += 20;
                if (y > 750) break;
            }
        }
    }
}