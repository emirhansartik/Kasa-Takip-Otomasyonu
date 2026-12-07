using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace Kasa_Takip_Otomasyonu
{
    public partial class FrmKasalar : Form
    {
        // Veritabanı bağlantı adresini tek merkezden yönetmek için oluşturduğumuz sınıftan nesne türetiyoruz
        private readonly Baglanti bgl = new Baglanti();

        public FrmKasalar()
        {
            InitializeComponent();
        }

        // Form ekrana ilk yüklendiğinde otomatik çalışan metot
        private void FrmKasalar_Load(object sender, EventArgs e)
        {
            // Açılır kutu (ComboBox) boş görünmesin diye ilk elemanı (Nakit) seçili getiriyoruz
            if (cmbKasaTuru.Items.Count > 0)
            {
                cmbKasaTuru.SelectedIndex = 0;
            }

            // Form açılır açılmaz mevcut kasaları tabloya doldur
            KasaListele();
        }

        // VERİTABANINDAN VERİ ÇEKİP TABLOYA YAZDIRMA METODU (SELECT)
        private void KasaListele()
        {
            try
            {
                // 'using' bloğu: İşlem bittiği an açık kalan SQL bağlantısını RAM'den otomatik temizler
                using (SqlConnection conn = bgl.Baglan())
                {
                    // AS [...] kullanarak veritabanındaki kolon adlarını ekranda Türkçe başlık olarak gösteriyoruz
                    string sorgu = "SELECT KasaId AS [ID], KasaAd AS [Kasa Adı], KasaTuru AS [Kasa Türü], Bakiye FROM Kasalar ORDER BY KasaId ASC";

                    // SqlDataAdapter: Veritabanından toplu veri okuyup sanal tabloya aktaran köprü sınıfıdır
                    SqlDataAdapter da = new SqlDataAdapter(sorgu, conn);

                    // DataTable: Verileri C# tarafında hafızada tuttuğumuz sanal tablo yapısıdır
                    DataTable dt = new DataTable();
                    da.Fill(dt); // Çekilen verileri sanal tabloya doldur

                    // Sanal tablodaki verileri ekrandaki DataGridView aracına bağlıyoruz
                    dataGridView1.DataSource = dt;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kasalar listelenirken hata oluştu: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Ekleme, silme ve güncelleme sonrası giriş kutularını temizleyen yardımcı metot
        private void Temizle()
        {
            txtKasaId.Clear();
            txtKasaAd.Clear();
            txtBakiye.Clear();
            if (cmbKasaTuru.Items.Count > 0) cmbKasaTuru.SelectedIndex = 0;
            txtKasaAd.Focus(); // İmleci tekrar Kasa Adı kutusuna odaklar
        }

        // KASA LİSTESİ BUTONU
        private void btnListele_Click(object sender, EventArgs e)
        {
            KasaListele();
        }

        // YENİ KASA EKLEME BUTONU (INSERT)
        private void btnEkle_Click(object sender, EventArgs e)
        {
            // Boş veri veya sayı olmayan bakiye girilmesini engelliyoruz (Validation)
            if (string.IsNullOrWhiteSpace(txtKasaAd.Text) || !decimal.TryParse(txtBakiye.Text.Trim(), out decimal bakiye))
            {
                MessageBox.Show("Lütfen geçerli bir kasa adı ve sayısal bakiye giriniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = bgl.Baglan())
                {
                    // SQL Injection güvenliği ve tip dönüşüm hatası almamak için @parametre yapısı kullanıyoruz
                    string sorgu = "INSERT INTO Kasalar (KasaAd, KasaTuru, Bakiye) VALUES (@ad, @tur, @bakiye)";

                    // SqlCommand: INSERT, UPDATE, DELETE gibi sorguları veritabanında çalıştıran sınıftır
                    SqlCommand cmd = new SqlCommand(sorgu, conn);
                    cmd.Parameters.AddWithValue("@ad", txtKasaAd.Text.Trim());
                    cmd.Parameters.AddWithValue("@tur", cmbKasaTuru.Text);
                    cmd.Parameters.AddWithValue("@bakiye", bakiye);

                    // ExecuteNonQuery: Geriye tablo döndürmeyen (ekleme/silme/güncelleme) sorguları çalıştırır
                    cmd.ExecuteNonQuery();
                }

                MessageBox.Show("Yeni kasa başarıyla eklendi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Temizle();
                KasaListele(); // Tabloyu en güncel haliyle yenile
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ekleme hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // KASA SİLME BUTONU (DELETE)
        private void btnSil_Click(object sender, EventArgs e)
        {
            // ID kutusu boşsa veya sayı değilse silme işlemini durdur
            if (!int.TryParse(txtKasaId.Text.Trim(), out int id))
            {
                MessageBox.Show("Lütfen önce tablodan silinecek kasaya tıklayınız!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = bgl.Baglan())
                {
                    // WHERE şartı koymazsak tablodaki tüm kasalar silinir, bu yüzden ID'ye göre siliyoruz
                    string sorgu = "DELETE FROM Kasalar WHERE KasaId = @id";
                    SqlCommand cmd = new SqlCommand(sorgu, conn);
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }

                MessageBox.Show("Seçili kasa silindi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Temizle();
                KasaListele();
            }
            catch (Exception ex)
            {
                // Foreign Key kısıtlaması varsa (kasaya bağlı gelir/gider kaydı varsa) SQL silmeye izin vermez
                MessageBox.Show("Silme hatası (bu kasaya bağlı işlem kaydı olabilir): " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // KASA GÜNCELLEME BUTONU (UPDATE)
        private void btnGuncelle_Click(object sender, EventArgs e)
        {
            if (!int.TryParse(txtKasaId.Text.Trim(), out int id) || !decimal.TryParse(txtBakiye.Text.Trim(), out decimal bakiye))
            {
                MessageBox.Show("Lütfen tablodan güncellenecek kasayı seçip geçerli değerler giriniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = bgl.Baglan())
                {
                    string sorgu = "UPDATE Kasalar SET KasaAd = @ad, KasaTuru = @tur, Bakiye = @bakiye WHERE KasaId = @id";
                    SqlCommand cmd = new SqlCommand(sorgu, conn);
                    cmd.Parameters.AddWithValue("@ad", txtKasaAd.Text.Trim());
                    cmd.Parameters.AddWithValue("@tur", cmbKasaTuru.Text);
                    cmd.Parameters.AddWithValue("@bakiye", bakiye);
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }

                MessageBox.Show("Kasa bilgileri güncellendi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Temizle();
                KasaListele();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Güncelleme hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // TABLODAN BİR SATIRA TIKLAYINCA VERİLERİ YUKARIDAKİ KUTULARA DOLDURMA
        private void dataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            // e.RowIndex >= 0 kontrolü: Kullanıcı en üstteki sütun başlığına tıklarsa program çökmesin diye koyuyoruz
            if (e.RowIndex >= 0)
            {
                txtKasaId.Text = dataGridView1.Rows[e.RowIndex].Cells[0].Value?.ToString();
                txtKasaAd.Text = dataGridView1.Rows[e.RowIndex].Cells[1].Value?.ToString();
                cmbKasaTuru.Text = dataGridView1.Rows[e.RowIndex].Cells[2].Value?.ToString();
                txtBakiye.Text = dataGridView1.Rows[e.RowIndex].Cells[3].Value?.ToString();
            }
        }

        // SOL MENÜ GEÇİŞLERİ
        private void button1_Click(object sender, EventArgs e) // Kategoriler Butonu
        {
            FrmCategories frm = new FrmCategories();
            frm.FormClosed += (s, args) => Application.Exit();
            frm.Show();
            this.Hide();
        }

        private void frmDashboardForm_Click_1(object sender, EventArgs e) // Dashboard Butonu
        {
            FrmDashboard frm = new FrmDashboard();
            frm.FormClosed += (s, args) => Application.Exit();
            frm.Show();
            this.Hide();
        }

        private void btnExit_Click(object sender, EventArgs e) // Çıkış Yap Butonu
        {
            Application.Exit();
        }

        private void btnCategoriesForm_Click(object sender, EventArgs e)
        {
            FrmCategories frm = new FrmCategories();
            frm.FormClosed += (s, args) => Application.Exit();
            frm.Show();
            this.Hide();
        }

        private void btnExit_Click_1(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void btnSettings_Click(object sender, EventArgs e)
        {
            FrmButceLimitleri frm = new FrmButceLimitleri();
            frm.FormClosed += (s, args) => Application.Exit();
            frm.Show();
            this.Hide();
        }

        private void btnBillForm_Click(object sender, EventArgs e)
        {
            FrmGelirGider frm = new FrmGelirGider();
            frm.FormClosed += (s, args) => Application.Exit();
            frm.Show();
            this.Hide();
        }

        private void btnBankProcessForm_Click(object sender, EventArgs e)
        {
            FrmKasaHareketleri frm = new FrmKasaHareketleri();
            frm.FormClosed += (s, args) => Application.Exit();
            frm.Show();
            this.Hide();
        }
    }
}