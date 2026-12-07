using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Printing; // PDF yazdırma ve çizim motoru için gerekli kütüphane
using System.Windows.Forms;

namespace Kasa_Takip_Otomasyonu
{
    public partial class FrmGelirGider : Form
    {
        // Ortak veritabanı bağlantı sınıfımızdan nesne türetiyoruz
        private readonly Baglanti bgl = new Baglanti();

        public FrmGelirGider()
        {
            InitializeComponent();

            // Form açılır açılmaz kutuların dolmasını ve eski metnin temizlenmesini garantiye alıyoruz
            txtTutar.Clear();
            ComboBoxDoldur();
            IslemleriListele();
        }

        private void FrmGelirGider_Load(object sender, EventArgs e)
        {
        }

        // İŞLEM TÜRÜ, KATEGORİ VE KASALARI COMBOBOX'LARA DOLDURMA METODU
        private void ComboBoxDoldur()
        {
            try
            {
                // 1. İşlem Türü seçeneklerini kod tarafında ekliyoruz
                cmbIslemTuru.Items.Clear();
                cmbIslemTuru.Items.Add("Gelir");
                cmbIslemTuru.Items.Add("Gider");
                cmbIslemTuru.SelectedIndex = 0;

                using (SqlConnection conn = bgl.Baglan())
                {
                    // 2. Kategorileri veritabanından çekip ComboBox'a bağlıyoruz
                    SqlDataAdapter daKat = new SqlDataAdapter("SELECT KategoriId, KategoriAd FROM Kategoriler ORDER BY KategoriAd ASC", conn);
                    DataTable dtKat = new DataTable();
                    daKat.Fill(dtKat);
                    cmbKategori.DisplayMember = "KategoriAd"; // Kullanıcının ekranda gördüğü metin
                    cmbKategori.ValueMember = "KategoriId";   // Arka planda SQL'e gönderilen ID
                    cmbKategori.DataSource = dtKat;

                    // 3. Kasaları veritabanından çekip ComboBox'a bağlıyoruz
                    SqlDataAdapter daKasa = new SqlDataAdapter("SELECT KasaId, KasaAd FROM Kasalar ORDER BY KasaAd ASC", conn);
                    DataTable dtKasa = new DataTable();
                    daKasa.Fill(dtKasa);
                    cmbKasa.DisplayMember = "KasaAd";
                    cmbKasa.ValueMember = "KasaId";
                    cmbKasa.DataSource = dtKasa;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Listeler yüklenemedi: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // GELİR VE GİDERLERİ İLİŞKİLİ TABLOLARLA LİSTELEME (ÇİFT INNER JOIN)
        private void IslemleriListele()
        {
            try
            {
                using (SqlConnection conn = bgl.Baglan())
                {
                    // Çift INNER JOIN: Kategoriler ve Kasalar tablolarını birleştirerek ID yerine isimlerini getiriyoruz
                    string sorgu = @"SELECT G.IslemId AS [ID], 
                                            G.Baslik AS [Başlık], 
                                            G.Tutar AS [Tutar], 
                                            G.IslemTuru AS [Tür], 
                                            K.KategoriAd AS [Kategori], 
                                            Ks.KasaAd AS [Kasa], 
                                            G.Tarih AS [Tarih]
                                     FROM GelirGiderler G
                                     INNER JOIN Kategoriler K ON G.KategoriId = K.KategoriId
                                     INNER JOIN Kasalar Ks ON G.KasaId = Ks.KasaId
                                     ORDER BY G.IslemId DESC";

                    SqlDataAdapter da = new SqlDataAdapter(sorgu, conn);
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dataGridView1.DataSource = dt;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Listeleme hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Giriş kutularını temizleyen yardımcı metot
        private void Temizle()
        {
            txtIslemId.Clear();
            txtBaslik.Clear();
            txtTutar.Clear();
            if (cmbIslemTuru.Items.Count > 0) cmbIslemTuru.SelectedIndex = 0;
            txtBaslik.Focus();
        }

        // LİSTELE BUTONU
        private void btnListele_Click(object sender, EventArgs e)
        {
            IslemleriListele();
        }

        // YENİ GELİR/GİDER EKLEME + İLGİLİ KASANIN BAKİYESİNİ OTOMATİK GÜNCELLEME
        private void btnEkle_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtBaslik.Text) || !decimal.TryParse(txtTutar.Text.Trim(), out decimal tutar))
            {
                MessageBox.Show("Lütfen geçerli bir başlık ve tutar giriniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (cmbKategori.SelectedValue == null || cmbKasa.SelectedValue == null)
            {
                MessageBox.Show("Lütfen kategori ve kasa seçiniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string islemTuru = cmbIslemTuru.Text;
            int kategoriId = Convert.ToInt32(cmbKategori.SelectedValue);
            int kasaId = Convert.ToInt32(cmbKasa.SelectedValue);

            try
            {
                using (SqlConnection conn = bgl.Baglan())
                {
                    // 1. Adım: İşlemi GelirGiderler tablosuna kaydet
                    string sorguEkle = @"INSERT INTO GelirGiderler (Baslik, Tutar, IslemTuru, Tarih, KategoriId, KasaId) 
                                         VALUES (@baslik, @tutar, @tur, GETDATE(), @katId, @kasaId)";
                    SqlCommand cmd = new SqlCommand(sorguEkle, conn);
                    cmd.Parameters.AddWithValue("@baslik", txtBaslik.Text.Trim());
                    cmd.Parameters.AddWithValue("@tutar", tutar);
                    cmd.Parameters.AddWithValue("@tur", islemTuru);
                    cmd.Parameters.AddWithValue("@katId", kategoriId);
                    cmd.Parameters.AddWithValue("@kasaId", kasaId);
                    cmd.ExecuteNonQuery();

                    // 2. Adım: İşlem 'Gelir' ise kasa bakiyesini artır, 'Gider' ise kasa bakiyesinden düş
                    string sorguBakiye = islemTuru == "Gelir"
                        ? "UPDATE Kasalar SET Bakiye = Bakiye + @tutar WHERE KasaId = @kasaId"
                        : "UPDATE Kasalar SET Bakiye = Bakiye - @tutar WHERE KasaId = @kasaId";

                    SqlCommand cmdBakiye = new SqlCommand(sorguBakiye, conn);
                    cmdBakiye.Parameters.AddWithValue("@tutar", tutar);
                    cmdBakiye.Parameters.AddWithValue("@kasaId", kasaId);
                    cmdBakiye.ExecuteNonQuery();
                }

                MessageBox.Show("İşlem kaydedildi ve kasa bakiyesi otomatik güncellendi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Temizle();
                IslemleriListele();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ekleme hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // İŞLEM SİLME BUTONU (DELETE)
        private void btnSil_Click(object sender, EventArgs e)
        {
            if (!int.TryParse(txtIslemId.Text.Trim(), out int id))
            {
                MessageBox.Show("Lütfen tablodan silinecek işleme tıklayınız!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = bgl.Baglan())
                {
                    string sorgu = "DELETE FROM GelirGiderler WHERE IslemId = @id";
                    SqlCommand cmd = new SqlCommand(sorgu, conn);
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }

                MessageBox.Show("Seçili işlem silindi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Temizle();
                IslemleriListele();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Silme hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // İŞLEM GÜNCELLEME BUTONU (UPDATE)
        private void btnGuncelle_Click(object sender, EventArgs e)
        {
            if (!int.TryParse(txtIslemId.Text.Trim(), out int id) || !decimal.TryParse(txtTutar.Text.Trim(), out decimal tutar))
            {
                MessageBox.Show("Lütfen tablodan güncellenecek işlemi seçip geçerli değerler giriniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                using (SqlConnection conn = bgl.Baglan())
                {
                    string sorgu = @"UPDATE GelirGiderler 
                                     SET Baslik = @baslik, Tutar = @tutar, IslemTuru = @tur, KategoriId = @katId, KasaId = @kasaId 
                                     WHERE IslemId = @id";
                    SqlCommand cmd = new SqlCommand(sorgu, conn);
                    cmd.Parameters.AddWithValue("@baslik", txtBaslik.Text.Trim());
                    cmd.Parameters.AddWithValue("@tutar", tutar);
                    cmd.Parameters.AddWithValue("@tur", cmbIslemTuru.Text);
                    cmd.Parameters.AddWithValue("@katId", Convert.ToInt32(cmbKategori.SelectedValue));
                    cmd.Parameters.AddWithValue("@kasaId", Convert.ToInt32(cmbKasa.SelectedValue));
                    cmd.Parameters.AddWithValue("@id", id);
                    cmd.ExecuteNonQuery();
                }

                MessageBox.Show("İşlem bilgileri güncellendi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Temizle();
                IslemleriListele();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Güncelleme hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // PDF RAPOR OLUŞTURMA BUTONU (.NET PrintDocument + Microsoft Print to PDF)
        private void btnPdf_Click_1(object sender, EventArgs e)
        {
            if (dataGridView1.Rows.Count == 0)
            {
                MessageBox.Show("PDF oluşturmak için tabloda en az bir kayıt olmalıdır.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // SaveFileDialog: Kullanıcının PDF dosyasını nereye kaydedeceğini seçmesini sağlar
            SaveFileDialog sfd = new SaveFileDialog
            {
                Filter = "PDF Dosyası (*.pdf)|*.pdf",
                FileName = "Gelir_Gider_Raporu_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".pdf",
                Title = "PDF Raporunu Kaydet"
            };

            if (sfd.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    // PrintDocument: Sayfa üzerine Graphics ile yazı ve tablo çizdirip PDF sürücüsüne gönderir
                    PrintDocument pd = new PrintDocument();
                    pd.PrinterSettings.PrinterName = "Microsoft Print to PDF";
                    pd.PrinterSettings.PrintToFile = true;
                    pd.PrinterSettings.PrintFileName = sfd.FileName;

                    pd.PrintPage += (s, ev) =>
                    {
                        Font baslikFont = new Font("Calibri", 16, FontStyle.Bold);
                        Font altBaslikFont = new Font("Calibri", 10, FontStyle.Regular);
                        Font tabloBaslikFont = new Font("Calibri", 10, FontStyle.Bold);
                        Font satirFont = new Font("Calibri", 10, FontStyle.Regular);

                        int y = 50;

                        // Rapor Üst Başlığı
                        ev.Graphics.DrawString("KİŞİSEL BÜTÇE VE KASA TAKİP - GELİR / GİDER RAPORU", baslikFont, Brushes.Navy, 40, y);
                        y += 30;
                        ev.Graphics.DrawString("Rapor Tarihi: " + DateTime.Now.ToString("dd.MM.yyyy HH:mm"), altBaslikFont, Brushes.Gray, 40, y);
                        y += 30;
                        ev.Graphics.DrawLine(Pens.Black, 40, y, 780, y);
                        y += 15;

                        // Tablo Sütun Başlıkları
                        ev.Graphics.DrawString("ID", tabloBaslikFont, Brushes.Black, 40, y);
                        ev.Graphics.DrawString("Başlık", tabloBaslikFont, Brushes.Black, 80, y);
                        ev.Graphics.DrawString("Tutar", tabloBaslikFont, Brushes.Black, 280, y);
                        ev.Graphics.DrawString("Tür", tabloBaslikFont, Brushes.Black, 380, y);
                        ev.Graphics.DrawString("Kategori", tabloBaslikFont, Brushes.Black, 450, y);
                        ev.Graphics.DrawString("Kasa", tabloBaslikFont, Brushes.Black, 590, y);
                        ev.Graphics.DrawString("Tarih", tabloBaslikFont, Brushes.Black, 700, y);
                        y += 22;
                        ev.Graphics.DrawLine(Pens.Gray, 40, y, 780, y);
                        y += 10;

                        decimal toplamGelir = 0;
                        decimal toplamGider = 0;

                        // DataGridView satırlarını döngüyle PDF sayfasına yazdırıyoruz
                        foreach (DataGridViewRow row in dataGridView1.Rows)
                        {
                            if (row.IsNewRow) continue;

                            string id = row.Cells[0].Value?.ToString();
                            string baslik = row.Cells[1].Value?.ToString();
                            decimal tutar = Convert.ToDecimal(row.Cells[2].Value);
                            string tur = row.Cells[3].Value?.ToString();
                            string kategori = row.Cells[4].Value?.ToString();
                            string kasa = row.Cells[5].Value?.ToString();
                            string tarih = Convert.ToDateTime(row.Cells[6].Value).ToString("dd.MM.yyyy");

                            if (tur == "Gelir") toplamGelir += tutar;
                            else toplamGider += tutar;

                            ev.Graphics.DrawString(id, satirFont, Brushes.Black, 40, y);
                            ev.Graphics.DrawString(baslik, satirFont, Brushes.Black, 80, y);
                            ev.Graphics.DrawString(tutar.ToString("N2") + " ₺", satirFont, Brushes.Black, 280, y);
                            ev.Graphics.DrawString(tur, satirFont, Brushes.Black, 380, y);
                            ev.Graphics.DrawString(kategori, satirFont, Brushes.Black, 450, y);
                            ev.Graphics.DrawString(kasa, satirFont, Brushes.Black, 590, y);
                            ev.Graphics.DrawString(tarih, satirFont, Brushes.Black, 700, y);

                            y += 22;
                        }

                        // Alt Özet Bölümü
                        y += 15;
                        ev.Graphics.DrawLine(Pens.Black, 40, y, 780, y);
                        y += 15;
                        ev.Graphics.DrawString($"Toplam Gelir: {toplamGelir:N2} ₺   |   Toplam Gider: {toplamGider:N2} ₺   |   Net Fark: {(toplamGelir - toplamGider):N2} ₺", tabloBaslikFont, Brushes.DarkBlue, 40, y);
                    };

                    pd.Print(); // PDF dosyasını diske yazdır

                    MessageBox.Show("PDF raporu başarıyla oluşturuldu!", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    System.Diagnostics.Process.Start(sfd.FileName); // Oluşan PDF'i ekranda otomatik aç
                }
                catch (Exception ex)
                {
                    MessageBox.Show("PDF oluşturma hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }



        private void btnPdf_Click(object sender, EventArgs e)
        {
            
        }

        // TABLODAN SATIR SEÇİNCE KUTULARI DOLDURMA
        private void dataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                txtIslemId.Text = dataGridView1.Rows[e.RowIndex].Cells[0].Value?.ToString();
                txtBaslik.Text = dataGridView1.Rows[e.RowIndex].Cells[1].Value?.ToString();
                txtTutar.Text = dataGridView1.Rows[e.RowIndex].Cells[2].Value?.ToString();
                cmbIslemTuru.Text = dataGridView1.Rows[e.RowIndex].Cells[3].Value?.ToString();
                cmbKategori.Text = dataGridView1.Rows[e.RowIndex].Cells[4].Value?.ToString();
                cmbKasa.Text = dataGridView1.Rows[e.RowIndex].Cells[5].Value?.ToString();
            }
        }

        // SOL MENÜ GEÇİŞLERİ (Designer'daki tüm mevcut bağlantılar korunmuştur)
        private void btnCategories_Click(object sender, EventArgs e)
        {
            FrmCategories frm = new FrmCategories();
            frm.FormClosed += (s, args) => Application.Exit();
            frm.Show();
            this.Hide();
        }

        private void btnCategoriesForm_Click(object sender, EventArgs e)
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

        private void frmBanksForm_Click(object sender, EventArgs e)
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

        private void button5_Click(object sender, EventArgs e)
        {

        }

        private void btnButceLimitleri_Click(object sender, EventArgs e)
        {
            FrmButceLimitleri frm = new FrmButceLimitleri();
            frm.FormClosed += (s, args) => Application.Exit();
            frm.Show();
            this.Hide();
        }

        private void btnSettings_Click(object sender, EventArgs e)
        {

        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void btnBankProcessForm_Click(object sender, EventArgs e)
        {
            FrmKasaHareketleri frm = new FrmKasaHareketleri();
            frm.FormClosed += (s, args) => Application.Exit();
            frm.Show();
            this.Hide();
        }

        private void panel3_Paint(object sender, PaintEventArgs e)
        {
        }

        private void btnExit_Click_1(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void txtAra_TextChanged(object sender, EventArgs e)
        {
            try
            {
                using (SqlConnection conn = bgl.Baglan())
                {
                    // Başlık, Kategori, Kasa ve İşlem Türüne (Gelir/Gider) göre çok kriterli canlı arama
                    string sorgu = @"SELECT G.IslemId AS [ID], 
                                    G.Baslik AS [Başlık], 
                                    G.Tutar AS [Tutar], 
                                    G.IslemTuru AS [Tür], 
                                    K.KategoriAd AS [Kategori], 
                                    Ks.KasaAd AS [Kasa], 
                                    G.Tarih AS [Tarih]
                             FROM GelirGiderler G
                             INNER JOIN Kategoriler K ON G.KategoriId = K.KategoriId
                             INNER JOIN Kasalar Ks ON G.KasaId = Ks.KasaId
                             WHERE G.Baslik LIKE @ara 
                                OR K.KategoriAd LIKE @ara 
                                OR Ks.KasaAd LIKE @ara 
                                OR G.IslemTuru LIKE @ara
                             ORDER BY G.IslemId DESC";

                    SqlDataAdapter da = new SqlDataAdapter(sorgu, conn);
                    da.SelectCommand.Parameters.AddWithValue("@ara", "%" + txtAra.Text.Trim() + "%");
                    DataTable dt = new DataTable();
                    da.Fill(dt);
                    dataGridView1.DataSource = dt;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Arama hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}