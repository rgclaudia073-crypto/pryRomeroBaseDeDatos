using System;
using System.Data;
using System.Data.SqlClient;
using System.Data.OleDb;
using System.IO;
using System.Windows.Forms;

namespace pryRomeroBaseDeDatos
{
    public partial class Form1 : Form
    {
        private bool isAccess = false;

        public Form1()
        {
            InitializeComponent();
        }

        private void btnConnect_Click(object sender, EventArgs e)
        {
            try
            {
                LoadTables();
                MessageBox.Show("Conexión y carga de la lista de tablas completada.", "Conectado", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message, "Error de conexión", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnOpenFile_Click(object sender, EventArgs e)
        {
            if (openFileDialog1.ShowDialog() != DialogResult.OK)
                return;

            var path = openFileDialog1.FileName;
            if (!File.Exists(path))
            {
                MessageBox.Show("Archivo no encontrado.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Determine provider based on extension
            string ext = Path.GetExtension(path).ToLowerInvariant();
            string conn;
            if (ext == ".accdb")
            {
                conn = $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={path};Persist Security Info=False;";
                isAccess = true;
            }
            else if (ext == ".mdb")
            {
                conn = $"Provider=Microsoft.Jet.OLEDB.4.0;Data Source={path};User Id=admin;Password=;";
                isAccess = true;
            }
            else
            {
                // default to LocalDB attach for MDF
                conn = $"Data Source=(LocalDB)\\MSSQLLocalDB;AttachDbFilename={path};Integrated Security=True;Connect Timeout=30;";
                isAccess = false;
            }
            txtConnectionString.Text = conn;
            MessageBox.Show("Cadena de conexión creada. Pulse 'Conectar' para listar tablas.", "Archivo abierto", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void LoadTables()
        {
            cbTables.Items.Clear();
            string connStr = txtConnectionString.Text.Trim();
            if (string.IsNullOrEmpty(connStr))
                throw new InvalidOperationException("Ingrese una cadena de conexión.");

            // detect Access if connection string specifies provider
            bool useOleDb = isAccess || connStr.IndexOf("Provider=", StringComparison.OrdinalIgnoreCase) >= 0;

            if (useOleDb)
            {
                using (var conn = new OleDbConnection(connStr))
                {
                    conn.Open();
                    DataTable schema = conn.GetSchema("Tables");
                    foreach (DataRow row in schema.Rows)
                    {
                        string tableType = (row["TABLE_TYPE"] ?? string.Empty).ToString();
                        if (!string.Equals(tableType, "TABLE", StringComparison.OrdinalIgnoreCase))
                            continue;
                        string tableName = (row["TABLE_NAME"] ?? string.Empty).ToString();
                        // skip system tables that start with MSys
                        if (tableName.StartsWith("MSys", StringComparison.OrdinalIgnoreCase))
                            continue;
                        cbTables.Items.Add(tableName);
                    }
                    if (cbTables.Items.Count > 0)
                        cbTables.SelectedIndex = 0;
                }
            }
            else
            {
                using (var conn = new SqlConnection(connStr))
                {
                    conn.Open();
                    DataTable schema = conn.GetSchema("Tables");
                    foreach (DataRow row in schema.Rows)
                    {
                        string tableType = (row["TABLE_TYPE"] ?? string.Empty).ToString();
                        if (!string.Equals(tableType, "BASE TABLE", StringComparison.OrdinalIgnoreCase))
                            continue;
                        string tableSchema = (row["TABLE_SCHEMA"] ?? string.Empty).ToString();
                        string tableName = (row["TABLE_NAME"] ?? string.Empty).ToString();
                        cbTables.Items.Add($"{tableSchema}.{tableName}");
                    }
                    if (cbTables.Items.Count > 0)
                        cbTables.SelectedIndex = 0;
                }
            }
        }

        private void btnLoad_Click(object sender, EventArgs e)
        {
            try
            {
                LoadSelectedTable();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error cargando datos: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadSelectedTable()
        {
            string selected = cbTables.SelectedItem as string;
            if (string.IsNullOrEmpty(selected))
            {
                MessageBox.Show("Seleccione una tabla.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string connStr = txtConnectionString.Text.Trim();
            if (string.IsNullOrEmpty(connStr))
                throw new InvalidOperationException("Ingrese una cadena de conexión.");

            bool useOleDb = isAccess || connStr.IndexOf("Provider=", StringComparison.OrdinalIgnoreCase) >= 0;
            string query;
            if (useOleDb)
            {
                // Access does not use schema prefix
                query = $"SELECT * FROM [{selected}]";
                using (var conn = new OleDbConnection(connStr))
                using (var da = new OleDbDataAdapter(query, conn))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dgvData.DataSource = dt;
                }
            }
            else
            {
                query = $"SELECT * FROM {selected}";
                using (var conn = new SqlConnection(connStr))
                using (var da = new SqlDataAdapter(query, conn))
                {
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dgvData.DataSource = dt;
                }
            }
        }

        private void cbTables_SelectedIndexChanged(object sender, EventArgs e)
        {
            // opcional: cargar automáticamente al cambiar tabla
            // LoadSelectedTable();
        }

        private void Form1_Load(object sender, EventArgs e)
        {

        }
    }
}
