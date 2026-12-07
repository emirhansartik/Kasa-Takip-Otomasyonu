using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace Kasa_Takip_Otomasyonu
{
    public partial class FrmButceLimitleri : Form
    {
        // Ortak bağlantı sınıfımızdan nesne türetiyoruz
        private readonly Baglanti bgl = new Baglanti();

        public FrmButceLimitleri()
        {
            InitializeComponent();
        }

        // Form açıldığında önce kategorileri ComboBox'a doldurur, ardından mevcut limitleri listeler
        private void FrmButceLimitleri_Load(object sender, EventArgs e)
        {
            KategorileriGetir();
            LimitListele();
        }

        // KATEGORİLERİ VERİTABANINDAN ÇEKİP COMBOBOX'A DOLDURMA METODU
        private void KategorileriGetir()
        {
            try
            {
                using (SqlConnection conn = bgl.Baglan())
                {
                    string sorgu = "SELECT KategoriId, KategoriAd FROM Kategoriler ORDER BY KategoriAd ASC";
                    SqlDataAdapter da = new SqlDataAdapter(sorgu, conn);
                    DataTable dt = new DataTable();
                    da.Fill(dt);

                    // DisplayMember: Kullanıcının açılır listede göreceği kategori adıdır
                    cmbKategori.DisplayMember = "KategoriAd";
                    // ValueMember: Arka planda veritabanına Foreign Key olarak kaydedilecek ID değeridir
                    cmbKategori.ValueMember = "KategoriId";
                    cmbKategori.DataSource = dt;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kategoriler yüklenemedi: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // BÜTÇE LİMİTLERİNİ KATEGORİ ADLARIYLA BİRLİKTE LİSTELEME (INNER JOIN)
        private void LimitListele()
        {
            try
            {
                using (SqlConnection conn = bgl.Baglan())
                {
                    // INNER JOIN: ButceLimitleri tablosundaki KategoriId ile Kategoriler tablosunu birleştirip
                    // ekranda sayı (ID) yerine kategori adını göstermemizi sağlar
                    string sorgu = @"SELECT B.LimitId AS [ID], 
                                            K.KategoriAd AS [Kategori], 
                                            B.AylikLimit AS [Aylık Limit], 
                                            B.Donem AS [Dönem]
                                     FROM ButceLimitleri B
                                     INNER JOIN Kategoriler K ON B.KategoriId = K.KategoriId
                                     ORDER BY B.LimitId DESC";

                    SqlDataAdapter da = new SqlDataAdapter(sorgu, conn);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dataGridView1.DataSource = dt;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Limitler listelenirken hata oluştu: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // İşlem sonrası kutuları temizleme metodu
        private void Temizle()
        {
            txtLimitId.Clear();
            txtAylikLimit.Clear();
            txtDonem.Text = "2026-12";
            if (cmbKategori.Items.Count > 0) cmbKategori.SelectedIndex = 0;
            txtAylikLimit.Focus();
        }

        // LİMİT LİSTESİ BUTONU
        private void btnListele_Click(object sender, EventArgs e)
        {
            LimitListele();
        }

        // YENİ LİMİT EKLEME BUTONU (INSERT)
        private void btnEkle_Click(object sender, EventArgs e)
        {
            // ComboBox boşsa, dönem girilmediyse veya limit sayısal değilse işlemi durdur
            if (cmbKategori.SelectedValue == null || string.IsNullOrWhiteSpace(txtDonem.Text) || !decimal.TryParse(txtAylikLimit.Text.Trim(), out decimal limit))
            {
                MessageBox.Show("Lütfen kategori seçip geçerli bir aylık limit ve dönem giriniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = bgl.Baglan())
                {
                    string sorgu = "INSERT INTO ButceLimitleri (KategoriId, AylikLimit, Donem) VALUES (@katId, @limit, @donem)";
                    SqlCommand cmd = new SqlCommand(sorgu, conn);

                    // SelectedValue ile seçilen kategorinin veritabanındaki ID numarasını alıyoruz
                    cmd.Parameters.AddWithValue("@katId", Convert.ToInt32(cmbKategori.SelectedValue));
                    cmd.Parameters.AddWithValue("@limit", limit);
                    cmd.Parameters.AddWithValue("@donem", txtDonem.Text.Trim());

                    cmd.ExecuteNonQuery();
                }

                MessageBox.Show("Bütçe limiti başarıyla eklendi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Temizle();
                LimitListele();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ekleme hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // LİMİT SİLME BUTONU (DELETE)
        private void btnSil_Click(object sender, EventArgs e)
        {
            if (!int.TryParse(txtLimitId.Text.Trim(), out int id))
            {
                MessageBox.Show("Lütfen tablodan silinecek limite tıklayınız!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = bgl.Baglan())
                {
                    string sorgu = "DELETE FROM ButceLimitleri WHERE LimitId = @id";
                    SqlCommand cmd = new SqlCommand(sorgu, conn);
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }

                MessageBox.Show("Seçili bütçe limiti silindi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Temizle();
                LimitListele();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Silme hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // LİMİT GÜNCELLEME BUTONU (UPDATE)
        private void btnGuncelle_Click(object sender, EventArgs e)
        {
            if (!int.TryParse(txtLimitId.Text.Trim(), out int id) || !decimal.TryParse(txtAylikLimit.Text.Trim(), out decimal limit))
            {
                MessageBox.Show("Lütfen tablodan güncellenecek limiti seçip geçerli değerler giriniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = bgl.Baglan())
                {
                    string sorgu = "UPDATE ButceLimitleri SET KategoriId = @katId, AylikLimit = @limit, Donem = @donem WHERE LimitId = @id";
                    SqlCommand cmd = new SqlCommand(sorgu, conn);
                    cmd.Parameters.AddWithValue("@katId", Convert.ToInt32(cmbKategori.SelectedValue));
                    cmd.Parameters.AddWithValue("@limit", limit);
                    cmd.Parameters.AddWithValue("@donem", txtDonem.Text.Trim());
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }

                MessageBox.Show("Bütçe limiti güncellendi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Temizle();
                LimitListele();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Güncelleme hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // TABLODAN SATIR SEÇİNCE BİLGİLERİ YUKARI AKTARMA
        private void dataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                txtLimitId.Text = dataGridView1.Rows[e.RowIndex].Cells[0].Value?.ToString();
                cmbKategori.Text = dataGridView1.Rows[e.RowIndex].Cells[1].Value?.ToString();
                txtAylikLimit.Text = dataGridView1.Rows[e.RowIndex].Cells[2].Value?.ToString();
                txtDonem.Text = dataGridView1.Rows[e.RowIndex].Cells[3].Value?.ToString();
            }
        }

        // SOL MENÜ GEÇİŞLERİ
        private void btnCategories_Click(object sender, EventArgs e)
        {
            FrmCategories frm = new FrmCategories();
            frm.FormClosed += (s, args) => Application.Exit();
            frm.Show();
            this.Hide();
        }

        private void btnKasalar_Click(object sender, EventArgs e)
        {
            FrmKasalar frm = new FrmKasalar();
            frm.FormClosed += (s, args) => Application.Exit();
            frm.Show();
            this.Hide();
        }

        private void btnDashboard_Click(object sender, EventArgs e)
        {
            FrmDashboard frm = new FrmDashboard();
            frm.FormClosed += (s, args) => Application.Exit();
            frm.Show();
            this.Hide();
        }

        private void btnExit_Click(object sender, EventArgs e)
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

        private void frmBanksForm_Click(object sender, EventArgs e)
        {
            FrmKasalar frm = new FrmKasalar();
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

        private void btnExit_Click_1(object sender, EventArgs e)
        {
            Application.Exit();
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