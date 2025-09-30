using System;
using System.Collections.ObjectModel;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using EvidenceUploader.Data;
using EvidenceUploader.Models;
// Evitar conflicto con WinForms al usar MessageBox:
using WpfMessageBox = System.Windows.MessageBox;

namespace EvidenceUploader
{
    public partial class MainWindow : Window
    {
        private readonly SchoolRepository _repo = new();
        private ObservableCollection<School> _schools = new();

        private bool _isEditing;
        private int _editingIndex = -1;

        public MainWindow()
        {
            InitializeComponent();

            // Actualiza UI reactiva al tipear

            txtRUEE.TextChanged += (_, __) => { UpdatePreview(); ToggleCaptureEnabled(); };
            txtGroup.TextChanged += (_, __) => { UpdatePreview(); };
            txtSchoolName.TextChanged += (_, __) => { UpdatePreview(); ToggleCaptureEnabled(); };
        }

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            var loaded = await _repo.LoadAsync();
            _schools = new ObservableCollection<School>(loaded);
            dataGridSchools.ItemsSource = _schools;

            UpdatePreview();
            UpdateButtonsEnabled();
        }

        private async void BtnSaveSchool_Click(object sender, RoutedEventArgs e)
        {
            var name = txtSchoolName.Text.Trim();
            var ruee = txtRUEE.Text.Trim();
            var group = txtGroup.Text.Trim();

            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(ruee))
            {
                WpfMessageBox.Show("Nombre y RUEE son obligatorios.");
                return;
            }

            var school = new School { Name = name, RUEE = ruee, Group = group };

            if (_isEditing && _editingIndex >= 0 && _editingIndex < _schools.Count)
            {
                _schools[_editingIndex] = school;
                _isEditing = false;
                _editingIndex = -1;
            }
            else
            {
                _schools.Add(school);
            }

            await _repo.SaveAsync(_schools.ToList());
            ClearForm();
        }

        private void BtnClearForm_Click(object sender, RoutedEventArgs e) => ClearForm();

        private void ClearForm()
        {
            txtSchoolName.Text = string.Empty;
            txtRUEE.Text = string.Empty;
            txtGroup.Text = string.Empty;

            _isEditing = false;
            _editingIndex = -1;

            UpdatePreview();
            UpdateButtonsEnabled();
        }

        private void BtnEditSelected_Click(object sender, RoutedEventArgs e)
        {
            if (dataGridSchools.SelectedItem is not School sel) return;

            _editingIndex = _schools.IndexOf(sel);
            _isEditing = true;

            txtSchoolName.Text = sel.Name;
            txtRUEE.Text = sel.RUEE;
            txtGroup.Text = sel.Group;

            UpdatePreview();
            UpdateButtonsEnabled();
        }

        private async void BtnDeleteSelected_Click(object sender, RoutedEventArgs e)
        {
            if (dataGridSchools.SelectedItem is not School sel) return;

            if (WpfMessageBox.Show($"¿Eliminar '{sel.Name}'?", "Confirmar",
                                   MessageBoxButton.YesNo) != MessageBoxResult.Yes)
                return;

            _schools.Remove(sel);
            await _repo.SaveAsync(_schools.ToList());

            if (_isEditing && _editingIndex >= 0) ClearForm();
            UpdateButtonsEnabled();
        }

        // ====== CAPTURA (solo pantalla principal + ocultar ventana) ======
        private async void BtnCapture_Click(object sender, RoutedEventArgs e)
        {
            var school = GetSchoolForCapture();
            if (school is null)
            {
                WpfMessageBox.Show("Seleccioná una escuela o completá Nombre y RUEE para capturar.");
                return;
            }

            try
            {
                // Ruta: Escritorio\Ceibal2
                var desktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                var dir = Path.Combine(desktop, "Ceibal2");
                Directory.CreateDirectory(dir);

                var fileName = BuildCaptureName(school.RUEE, school.Name, school.Group, DateTime.Now) + ".png";
                var fullPath = Path.Combine(dir, Sanitize(fileName));

                // --- Ocultar/minimizar antes de capturar ---
                var prevTopmost = Topmost;
                var prevState = WindowState;

                Topmost = false;            // evita quedarse por encima
                WindowState = WindowState.Minimized; // o: Hide();

                // Espera breve para que el sistema re-renderice sin esta ventana
                await Task.Delay(250);

                // Captura solo el monitor principal
                CapturePrimaryScreenToPng(fullPath);

                // Restaurar ventana
                WindowState = prevState;
                Topmost = prevTopmost;

                WpfMessageBox.Show($"Captura guardada:\n{fullPath}");
            }
            catch (Exception ex)
            {
                // Intentar restaurar si algo falla
                try { WindowState = WindowState.Normal; } catch { }
                WpfMessageBox.Show("Error al tomar la captura: " + ex.Message);
            }
        }

        private static void CapturePrimaryScreenToPng(string filePath)
        {
            // Usamos System.Windows.Forms.Screen sin importar su using para no chocar con WPF
            var bounds = System.Windows.Forms.Screen.PrimaryScreen.Bounds;

            using var bmp = new Bitmap(bounds.Width, bounds.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using var g = Graphics.FromImage(bmp);
            g.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, new System.Drawing.Size(bounds.Width, bounds.Height));
            bmp.Save(filePath, ImageFormat.Png);
        }
        // ====== FIN CAPTURA ======

        private static string Sanitize(string name)
        {
            foreach (var ch in Path.GetInvalidFileNameChars())
                name = name.Replace(ch.ToString(), "");
            return name.Trim();
        }

        private School? GetSchoolForCapture()
        {
            if (dataGridSchools.SelectedItem is School selected)
                return selected;

            var name = txtSchoolName.Text.Trim();
            var ruee = txtRUEE.Text.Trim();
            var group = txtGroup.Text.Trim();

            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(ruee))
                return null;

            return new School { Name = name, RUEE = ruee, Group = group };
        }

        private void UpdatePreview()
        {
            var name = string.IsNullOrWhiteSpace(txtSchoolName.Text) ? "<escuela>" : txtSchoolName.Text.Trim();
            var ruee = string.IsNullOrWhiteSpace(txtRUEE.Text) ? "<ruee>" : txtRUEE.Text.Trim();
            var group = string.IsNullOrWhiteSpace(txtGroup.Text) ? "<grupo>" : txtGroup.Text.Trim();

            txtPreviewName.Text = BuildCaptureName(ruee, name, group, DateTime.Now);
        }


        private void ToggleCaptureEnabled()
        {
            var formOk = !string.IsNullOrWhiteSpace(txtSchoolName?.Text)
                         && !string.IsNullOrWhiteSpace(txtRUEE?.Text);
            var hasSelection = dataGridSchools?.SelectedItem is School;
            btnCapture.IsEnabled = hasSelection || formOk;
        }

        private void UpdateButtonsEnabled()
        {
            var hasSelection = dataGridSchools?.SelectedItem is School;
            btnEdit.IsEnabled = hasSelection;
            btnDelete.IsEnabled = hasSelection;
            ToggleCaptureEnabled();
        }

        private void DataGridSchools_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateButtonsEnabled();
        }

        public static string BuildCaptureName(string ruee, string schoolName, string group, DateTime? now = null)
        {
            var t = now ?? DateTime.Now;
            // Formato: "día RUEE NombreEscuela Grupo"
            return $"{t.Day} {ruee} {schoolName} {group}".Trim();
        }

    }
}
