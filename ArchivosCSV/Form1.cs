using System;
using System.Data;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace ArchivosCSV
{
    public partial class Form1 : Form
    {
        private string? currentFilePath;
        private DataTable? table;

        public Form1()
        {
            InitializeComponent();

            dataGridView1.AllowUserToAddRows = true;
            dataGridView1.AllowUserToDeleteRows = true;
            dataGridView1.EditMode = DataGridViewEditMode.EditOnKeystrokeOrF2;

            EnsureDefaultStructure();
        }

        private void EnsureDefaultStructure()
        {
            if (table == null)
            {
                table = new DataTable("CSV");
                table.Columns.Add("Columna 1", typeof(string));
                table.Columns.Add("Columna 2", typeof(string));
                table.Columns.Add("Columna 3", typeof(string));
                table.Columns.Add("Columna 4", typeof(string));
                table.Columns.Add("Columna 5", typeof(string));
                dataGridView1.DataSource = table;
                currentFilePath = null;
                Text = "CSV - (nuevo)";
            }
        }

        private void btnAbrir_Click(object sender, EventArgs e)
        {
            using var ofd = new OpenFileDialog();
            ofd.Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*";
            if (ofd.ShowDialog() != DialogResult.OK) return;

            currentFilePath = ofd.FileName;
            try
            {
                table = LoadCsvToDataTable(currentFilePath);
                dataGridView1.DataSource = table;
                Text = $"CSV - {Path.GetFileName(currentFilePath)}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error abriendo CSV: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnCrear_Click(object sender, EventArgs e)
        {
            using var sfd = new SaveFileDialog();
            sfd.Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*";
            sfd.FileName = "nuevo.csv";
            if (sfd.ShowDialog() != DialogResult.OK) return;

            var path = sfd.FileName;
 
            try
            {
                SaveDataTableToCsv(table, path);
                currentFilePath = path;
                Text = $"CSV - {Path.GetFileName(currentFilePath)}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error creando CSV: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnEditar_Click(object sender, EventArgs e)
        {
            if (table == null)
            {
                MessageBox.Show("No hay datos para guardar.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (string.IsNullOrEmpty(currentFilePath))
            {
                using var sfd = new SaveFileDialog();
                sfd.Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*";
                sfd.FileName = "datos.csv";
                if (sfd.ShowDialog() != DialogResult.OK) return;
                currentFilePath = sfd.FileName;
            }

            try
            {
                SaveDataTableToCsv(table, currentFilePath);
                MessageBox.Show("Guardado correctamente.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Text = $"CSV - {Path.GetFileName(currentFilePath)}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error guardando CSV: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnRenombrar_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(currentFilePath) || !File.Exists(currentFilePath))
            {
                MessageBox.Show("No hay archivo cargado para renombrar.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using var sfd = new SaveFileDialog();
            sfd.InitialDirectory = Path.GetDirectoryName(currentFilePath)!;
            sfd.FileName = Path.GetFileName(currentFilePath);
            sfd.Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*";
            if (sfd.ShowDialog() != DialogResult.OK) return;

            var newPath = sfd.FileName;
            try
            {
                if (File.Exists(newPath))
                {
                    var dr = MessageBox.Show("El archivo destino ya existe. ¿Desea sobrescribirlo?", "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (dr != DialogResult.Yes) return;
                    File.Delete(newPath);
                }

                File.Move(currentFilePath, newPath);
                currentFilePath = newPath;
                Text = $"CSV - {Path.GetFileName(currentFilePath)}";
                MessageBox.Show("Renombrado correctamente.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error renombrando archivo: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Eliminar_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(currentFilePath) || !File.Exists(currentFilePath))
            {
                MessageBox.Show("No hay archivo cargado para eliminar.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var dr = MessageBox.Show($"¿Desea eliminar el archivo\n{currentFilePath}?", "Confirmar eliminación", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (dr != DialogResult.Yes) return;

            try
            {
                File.Delete(currentFilePath);
                currentFilePath = null;
                table = null;
                dataGridView1.DataSource = null;
                EnsureDefaultStructure();
                MessageBox.Show("Archivo eliminado.", "OK", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error eliminando archivo: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }


        private static DataTable LoadCsvToDataTable(string path, bool hasHeader = true, char separator = ',')
        {
            var dt = new DataTable("CSV");
            using var sr = new StreamReader(path, Encoding.UTF8);
            string? line;
            bool columnsCreated = false;

            while ((line = sr.ReadLine()) != null)
            {
                var fields = ParseCsvLine(line, separator);
                if (!columnsCreated)
                {
                    if (hasHeader)
                    {
                        foreach (var header in fields)
                        {
                            var colName = string.IsNullOrWhiteSpace(header) ? "Column" + dt.Columns.Count : header;
                            var unique = colName;
                            var idx = 1;
                            while (dt.Columns.Contains(unique))
                            {
                                unique = $"{colName}_{idx++}";
                            }
                            dt.Columns.Add(unique, typeof(string));
                        }
                    }
                    else
                    {
                        for (int i = 0; i < fields.Length; i++)
                            dt.Columns.Add("Column" + (i + 1), typeof(string));
                        dt.Rows.Add(fields);
                    }

                    columnsCreated = true;
                    if (hasHeader) continue;
                }
                else
                {
                    if (fields.Length > dt.Columns.Count)
                    {
                        int extra = fields.Length - dt.Columns.Count;
                        for (int i = 0; i < extra; i++)
                            dt.Columns.Add("ExtraCol" + (dt.Columns.Count + 1), typeof(string));
                    }

                    var row = dt.NewRow();
                    for (int i = 0; i < fields.Length; i++)
                        row[i] = fields[i];
                    dt.Rows.Add(row);
                }
            }

            return dt;
        }

        private static void SaveDataTableToCsv(DataTable dt, string path, char separator = ',')
        {
            using var sw = new StreamWriter(path, false, Encoding.UTF8);

            var headers = new string[dt.Columns.Count];
            for (int i = 0; i < dt.Columns.Count; i++)
                headers[i] = EscapeCsv(dt.Columns[i].ColumnName, separator);
            sw.WriteLine(string.Join(separator, headers));

            foreach (DataRow row in dt.Rows)
            {
                var fields = new string[dt.Columns.Count];
                for (int i = 0; i < dt.Columns.Count; i++)
                {
                    var val = row[i]?.ToString() ?? string.Empty;
                    fields[i] = EscapeCsv(val, separator);
                }
                sw.WriteLine(string.Join(separator, fields));
            }
        }

        private static string EscapeCsv(string field, char separator)
        {
            bool mustQuote = field.Contains(separator) || field.Contains('"') || field.Contains('\n') || field.Contains('\r');
            var escaped = field.Replace("\"", "\"\"");
            return mustQuote ? $"\"{escaped}\"" : escaped;
        }

        private static string[] ParseCsvLine(string line, char separator = ',')
        {
            var fields = new System.Collections.Generic.List<string>();
            var sb = new StringBuilder();
            bool inQuotes = false;
            for (int i = 0; i < line.Length; i++)
            {
                var c = line[i];
                if (c == '"')
                {
                    if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
                    {
                        sb.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = !inQuotes;
                    }
                }
                else if (c == separator && !inQuotes)
                {
                    fields.Add(sb.ToString());
                    sb.Clear();
                }
                else
                {
                    sb.Append(c);
                }
            }
            fields.Add(sb.ToString());
            return fields.ToArray();
        }

    }
}
