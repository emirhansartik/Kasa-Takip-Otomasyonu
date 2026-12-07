using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace Kasa_Takip_Otomasyonu
{
    public partial class FrmCategories : Form
    {
        // Ortak veritabanı bağlantı sınıfımızdan nesne türetiyoruz
        private readonly Baglanti bgl = new Baglanti();

        public FrmCategories()
        {
            InitializeComponent();
        }

        // Form ekrana ilk açıldığında otomatik çalışır
        private void FrmCategories_Load(object sender, EventArgs e)
        {
            KategoriListele();
        }

        // VERİTABANINDAN KATEGORİLERİ ÇEKİP TABLOYA BASMA METODU (SELECT)
        private void KategoriListele()
        {
            try
            {
                // 'using' bloğu: İşlem bitince açık kalan SQL bağlantısını RAM'den otomatik siler
                using (SqlConnection conn = bgl.Baglan())
                {
                    // AS [...] kullanarak veritabanı kolonlarını ekranda Türkçe başlıkla gösteriyoruz
                    string query = "SELECT KategoriId AS [ID], KategoriAd AS [Kategori Adı] FROM Kategoriler ORDER BY KategoriId ASC";

                    // SqlDataAdapter: Veritabanından toplu veri okuyup sanal tabloya aktaran köprüdür
                    SqlDataAdapter da = new SqlDataAdapter(query, conn);

                    // DataTable: Verileri C# tarafında hafızada tuttuğumuz sanal tablodur
                    DataTable dt = new DataTable();
                    da.Fill(dt); // Çekilen verileri sanal tabloya doldur

                    // Sanal tabloyu ekrandaki DataGridView aracına bağlıyoruz
                    dataGridView1.DataSource = dt;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Listeleme hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Ekleme, silme ve güncelleme sonrası kutuları temizleyen yardımcı metot
        private void Temizle()
        {
            txtCategoriesId.Clear();
            txtCategoriesName.Clear();
            txtCategoriesName.Focus(); // İmleci tekrar Kategori Adı kutusuna odaklar
        }

        // KATEGORİ LİSTESİ BUTONU
        private void btnCategoryList_Click(object sender, EventArgs e)
        {
            KategoriListele();
        }

        // YENİ KATEGORİ EKLEME BUTONU (INSERT)
        private void btnCreateCategory_Click(object sender, EventArgs e)
        {
            // Trim(): Kullanıcının metnin başına veya sonuna koyduğu gereksiz boşlukları siler
            string kategoriAd = txtCategoriesName.Text.Trim();

            // Kutu boşsa veritabanına boş kayıt atmamak için işlemi durduruyoruz
            if (string.IsNullOrEmpty(kategoriAd))
            {
                MessageBox.Show("Lütfen kategori adı girin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = bgl.Baglan())
                {
                    // SQL Injection güvenliği için değeri doğrudan değil @ad parametresiyle gönderiyoruz
                    string query = "INSERT INTO Kategoriler (KategoriAd) VALUES (@ad)";

                    // SqlCommand: Ekleme, silme ve güncelleme sorgularını çalıştıran sınıftır
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@ad", kategoriAd);

                    // ExecuteNonQuery: Geriye tablo döndürmeyen (Insert, Update, Delete) sorguları çalıştırır
                    cmd.ExecuteNonQuery();
                }

                MessageBox.Show("Kategori başarıyla eklendi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Temizle();
                KategoriListele(); // Tabloyu en güncel haliyle yenile
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ekleme hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // KATEGORİ SİLME BUTONU (DELETE)
        private void BtnRemoveCategory_Click(object sender, EventArgs e)
        {
            // int.TryParse: ID kutusu boşsa veya sayı değilse program çökmeden uyarı verir
            if (!int.TryParse(txtCategoriesId.Text.Trim(), out int id))
            {
                MessageBox.Show("Lütfen tablodan silinecek bir kategori seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = bgl.Baglan())
                {
                    // WHERE şartı ile sadece seçilen ID'ye sahip kaydı siliyoruz
                    string query = "DELETE FROM Kategoriler WHERE KategoriId = @id";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }

                MessageBox.Show("Kategori başarıyla silindi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Temizle();
                KategoriListele();
            }
            catch (Exception ex)
            {
                // Bu kategori Bütçe Limitleri veya Gelir-Gider tablosunda kullanılıyorsa SQL (Foreign Key) silmeye izin vermez
                MessageBox.Show("Silme hatası (bu kategoriye bağlı işlem veya limit olabilir): " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // KATEGORİ GÜNCELLEME BUTONU (UPDATE)
        private void btnUpdateCategory_Click(object sender, EventArgs e)
        {
            if (!int.TryParse(txtCategoriesId.Text.Trim(), out int id))
            {
                MessageBox.Show("Lütfen tablodan güncellenecek bir kategori seçin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string kategoriAd = txtCategoriesName.Text.Trim();
            if (string.IsNullOrEmpty(kategoriAd))
            {
                MessageBox.Show("Kategori adı boş bırakılamaz.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = bgl.Baglan())
                {
                    string query = "UPDATE Kategoriler SET KategoriAd = @ad WHERE KategoriId = @id";
                    SqlCommand cmd = new SqlCommand(query, conn);
                    cmd.Parameters.AddWithValue("@ad", kategoriAd);
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }

                MessageBox.Show("Kategori başarıyla güncellendi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Temizle();
                KategoriListele();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Güncelleme hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // TABLODAN SATIRA TIKLAYINCA BİLGİLERİ YUKARIDAKİ KUTULARA DOLDURMA
        private void dataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            // Başlık satırına (Index -1) tıklanırsa hata vermemesi için kontrol ediyoruz
            if (e.RowIndex >= 0)
            {
                txtCategoriesId.Text = dataGridView1.Rows[e.RowIndex].Cells[0].Value?.ToString();
                txtCategoriesName.Text = dataGridView1.Rows[e.RowIndex].Cells[1].Value?.ToString();
            }
        }

        // SOL MENÜ GEÇİŞLERİ (Designer bağlantıları bozulmasın diye mevcut metotlar korunmuştur)
        private void frmDashboardForm_Click_1(object sender, EventArgs e)
        {
            FrmDashboard frm = new FrmDashboard();
            // Yeni açılan form sağ üstten veya görev çubuğundan kapatılırsa gizli kalan bu formu da sonlandırır
            frm.FormClosed += (s, args) => Application.Exit();
            frm.Show();
            this.Hide();
        }

        private void button5_Click(object sender, EventArgs e)
        {
            FrmDashboard frm = new FrmDashboard();
            frm.FormClosed += (s, args) => Application.Exit();
            frm.Show();
            this.Hide();
        }

        private void frmBanksForm_Click(object sender, EventArgs e)
        {
            FrmKasalar frm = new FrmKasalar();
            frm.FormClosed += (s, args) => Application.Exit();
            frm.Show();
            this.Hide();
        }

        private void btnSettings_Click_1(object sender, EventArgs e)
        {
            FrmButceLimitleri frm = new FrmButceLimitleri();
            frm.FormClosed += (s, args) => Application.Exit();
            frm.Show();
            this.Hide();
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void btnExit_Click_1(object sender, EventArgs e)
        {
            Application.Exit();
        }

        // Henüz eklenmeyen formlar için boş bırakılan eski olay bağlantıları
        private void button1_Click(object sender, EventArgs e) { }
        private void btnBanksForm_Click_1(object sender, EventArgs e) { }
        private void button4_Click(object sender, EventArgs e) { }
        private void btnBankProcessesForm_Click(object sender, EventArgs e) { }
        private void btnSettings_Click(object sender, EventArgs e) { }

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