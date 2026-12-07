using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows.Forms;

namespace Kasa_Takip_Otomasyonu
{
    public partial class FrmKasaHareketleri : Form
    {
        // Ortak veritabanı bağlantı sınıfımızdan nesne türetiyoruz
        private readonly Baglanti bgl = new Baglanti();

        public FrmKasaHareketleri()
        {
            InitializeComponent();

            // Form açılır açılmaz açılır kutuları ve hareket geçmişini otomatik dolduruyoruz
            ComboBoxDoldur();
            HareketListele();
        }

        private void FrmKasaHareketleri_Load(object sender, EventArgs e)
        {
        }

        // HAREKET TÜRÜ VE KASALARI COMBOBOX'LARA DOLDURMA METODU
        private void ComboBoxDoldur()
        {
            try
            {
                // Banka ve kasa işlem türlerini kod tarafında tanımlıyoruz
                cmbHareketTuru.Items.Clear();
                cmbHareketTuru.Items.Add("Gelen Havale");
                cmbHareketTuru.Items.Add("Giden Havale");
                cmbHareketTuru.Items.Add("Para Yatırma");
                cmbHareketTuru.Items.Add("Para Çekme");
                cmbHareketTuru.SelectedIndex = 0;

                using (SqlConnection conn = bgl.Baglan())
                {
                    SqlDataAdapter daKasa = new SqlDataAdapter("SELECT KasaId, KasaAd FROM Kasalar ORDER BY KasaAd ASC", conn);
                    DataTable dtKasa = new DataTable();
                    daKasa.Fill(dtKasa);

                    cmbKasa.DisplayMember = "KasaAd"; // Kullanıcının ekranda gördüğü kasa adı
                    cmbKasa.ValueMember = "KasaId";   // Arka planda SQL'e gönderilen ID
                    cmbKasa.DataSource = dtKasa;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Listeler yüklenemedi: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // KASA HAREKETLERİNİ KASA ADLARIYLA BİRLİKTE LİSTELEME (INNER JOIN)
        private void HareketListele()
        {
            try
            {
                using (SqlConnection conn = bgl.Baglan())
                {
                    // INNER JOIN: KasaHareketleri tablosundaki KasaId ile Kasalar tablosunu birleştirip kasa adını getirir
                    string sorgu = @"SELECT H.HareketId AS [ID], 
                                            K.KasaAd AS [Kasa], 
                                            H.HareketTuru AS [Hareket Türü], 
                                            H.Tutar AS [Tutar], 
                                            H.Aciklama AS [Açıklama], 
                                            H.Tarih AS [Tarih]
                                     FROM KasaHareketleri H
                                     INNER JOIN Kasalar K ON H.KasaId = K.KasaId
                                     ORDER BY H.HareketId DESC";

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

        // Giriş kutularını sıfırlayan yardımcı metot
        private void Temizle()
        {
            txtHareketId.Clear();
            txtAciklama.Clear();
            txtTutar.Clear();
            if (cmbHareketTuru.Items.Count > 0) cmbHareketTuru.SelectedIndex = 0;
            txtAciklama.Focus();
        }

        // İşlem türünün kasaya para girişi mi çıkışı mı olduğunu belirleyen yardımcı metot
        private bool ParaGirisiMi(string hareketTuru)
        {
            return hareketTuru == "Gelen Havale" || hareketTuru == "Para Yatırma";
        }

        // LİSTELE BUTONU
        private void btnListele_Click(object sender, EventArgs e)
        {
            HareketListele();
        }

        // YENİ KASA HAREKETİ EKLEME (Yetersiz Bakiye Kontrolü + SqlTransaction)
        private void btnEkle_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtAciklama.Text) || !decimal.TryParse(txtTutar.Text.Trim(), out decimal tutar) || tutar <= 0)
            {
                MessageBox.Show("Lütfen geçerli bir açıklama ve sıfırdan büyük bir tutar giriniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (cmbKasa.SelectedValue == null)
            {
                MessageBox.Show("Lütfen işlem yapılacak kasayı seçiniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string hareketTuru = cmbHareketTuru.Text;
            int kasaId = Convert.ToInt32(cmbKasa.SelectedValue);
            bool girisMi = ParaGirisiMi(hareketTuru);

            try
            {
                using (SqlConnection conn = bgl.Baglan())
                {
                    // 1. KONTROL: Para çıkışı yapılacaksa kasada yeterli bakiye var mı kontrol ediyoruz
                    if (!girisMi)
                    {
                        SqlCommand cmdKontrol = new SqlCommand("SELECT Bakiye FROM Kasalar WHERE KasaId = @kasaId", conn);
                        cmdKontrol.Parameters.AddWithValue("@kasaId", kasaId);
                        decimal mevcutBakiye = Convert.ToDecimal(cmdKontrol.ExecuteScalar());

                        if (mevcutBakiye < tutar)
                        {
                            MessageBox.Show($"Yetersiz bakiye! Seçili kasadaki mevcut tutar: {mevcutBakiye:N2} ₺", "Bakiye Uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                    }

                    // 2. ADIM: SqlTransaction başlatıyoruz (İki tablo güncellenirken veri tutarlılığını korur)
                    SqlTransaction tr = conn.BeginTransaction();

                    try
                    {
                        // KasaHareketleri tablosuna kaydı ekle
                        string sorguEkle = @"INSERT INTO KasaHareketleri (KasaId, HareketTuru, Tutar, Aciklama, Tarih) 
                                             VALUES (@kasaId, @tur, @tutar, @aciklama, GETDATE())";
                        SqlCommand cmd = new SqlCommand(sorguEkle, conn, tr);
                        cmd.Parameters.AddWithValue("@kasaId", kasaId);
                        cmd.Parameters.AddWithValue("@tur", hareketTuru);
                        cmd.Parameters.AddWithValue("@tutar", tutar);
                        cmd.Parameters.AddWithValue("@aciklama", txtAciklama.Text.Trim());
                        cmd.ExecuteNonQuery();

                        // İlgili kasanın bakiyesini güncelle
                        string sorguBakiye = girisMi
                            ? "UPDATE Kasalar SET Bakiye = Bakiye + @tutar WHERE KasaId = @kasaId"
                            : "UPDATE Kasalar SET Bakiye = Bakiye - @tutar WHERE KasaId = @kasaId";

                        SqlCommand cmdBakiye = new SqlCommand(sorguBakiye, conn, tr);
                        cmdBakiye.Parameters.AddWithValue("@tutar", tutar);
                        cmdBakiye.Parameters.AddWithValue("@kasaId", kasaId);
                        cmdBakiye.ExecuteNonQuery();

                        // Her iki sorgu da hatasız tamamlandıysa işlemi kalıcı olarak onayla
                        tr.Commit();
                    }
                    catch
                    {
                        // Herhangi bir adımda hata çıkarsa yapılan tüm değişiklikleri geri al
                        tr.Rollback();
                        throw;
                    }
                }

                MessageBox.Show("Kasa hareketi kaydedildi ve kasa bakiyesi güncellendi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Temizle();
                HareketListele();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ekleme hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // HAREKET SİLME BUTONU (Onay Penceresi + Eski Bakiyeyi Geri Alma)
        private void btnSil_Click(object sender, EventArgs e)
        {
            if (!int.TryParse(txtHareketId.Text.Trim(), out int id))
            {
                MessageBox.Show("Lütfen tablodan silinecek harekete tıklayınız!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult onay = MessageBox.Show("Seçili hareket silinecek ve kasa bakiyesi eski haline döndürülecektir. Onaylıyor musunuz?",
                                                "Silme Onayı", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (onay != DialogResult.Yes) return;

            try
            {
                using (SqlConnection conn = bgl.Baglan())
                {
                    SqlTransaction tr = conn.BeginTransaction();

                    try
                    {
                        // 1. Önce silinecek hareketin bilgilerini okuyup bakiyeye etkisini tespit ediyoruz
                        int eskiKasaId = 0;
                        string eskiTur = "";
                        decimal eskiTutar = 0;

                        SqlCommand cmdBul = new SqlCommand("SELECT KasaId, HareketTuru, Tutar FROM KasaHareketleri WHERE HareketId = @id", conn, tr);
                        cmdBul.Parameters.AddWithValue("@id", id);

                        using (SqlDataReader dr = cmdBul.ExecuteReader())
                        {
                            if (dr.Read())
                            {
                                eskiKasaId = Convert.ToInt32(dr["KasaId"]);
                                eskiTur = dr["HareketTuru"].ToString();
                                eskiTutar = Convert.ToDecimal(dr["Tutar"]);
                            }
                        }

                        // 2. Hareket kaydını tablodan sil
                        SqlCommand cmdSil = new SqlCommand("DELETE FROM KasaHareketleri WHERE HareketId = @id", conn, tr);
                        cmdSil.Parameters.AddWithValue("@id", id);
                        cmdSil.ExecuteNonQuery();

                        // 3. Ters kayıt mantığı: Silinen işlem para girişiyse bakiyeden düş, para çıkışıysa bakiyeye geri ekle
                        string sorguTelafi = ParaGirisiMi(eskiTur)
                            ? "UPDATE Kasalar SET Bakiye = Bakiye - @tutar WHERE KasaId = @kasaId"
                            : "UPDATE Kasalar SET Bakiye = Bakiye + @tutar WHERE KasaId = @kasaId";

                        SqlCommand cmdTelafi = new SqlCommand(sorguTelafi, conn, tr);
                        cmdTelafi.Parameters.AddWithValue("@tutar", eskiTutar);
                        cmdTelafi.Parameters.AddWithValue("@kasaId", eskiKasaId);
                        cmdTelafi.ExecuteNonQuery();

                        tr.Commit();
                    }
                    catch
                    {
                        tr.Rollback();
                        throw;
                    }
                }

                MessageBox.Show("Hareket silindi ve kasa bakiyesi telafi edildi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Temizle();
                HareketListele();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Silme hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // HAREKET GÜNCELLEME BUTONU (Eski Tutarı Geri Alıp Yeni Tutarı Bakiyeye İşleme)
        private void btnGuncelle_Click(object sender, EventArgs e)
        {
            if (!int.TryParse(txtHareketId.Text.Trim(), out int id) || !decimal.TryParse(txtTutar.Text.Trim(), out decimal yeniTutar) || yeniTutar <= 0)
            {
                MessageBox.Show("Lütfen tablodan güncellenecek hareketi seçip geçerli değerler giriniz!", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            int yeniKasaId = Convert.ToInt32(cmbKasa.SelectedValue);
            string yeniTur = cmbHareketTuru.Text;

            try
            {
                using (SqlConnection conn = bgl.Baglan())
                {
                    SqlTransaction tr = conn.BeginTransaction();

                    try
                    {
                        // 1. Güncelleme öncesi eski kaydı oku
                        int eskiKasaId = 0;
                        string eskiTur = "";
                        decimal eskiTutar = 0;

                        SqlCommand cmdBul = new SqlCommand("SELECT KasaId, HareketTuru, Tutar FROM KasaHareketleri WHERE HareketId = @id", conn, tr);
                        cmdBul.Parameters.AddWithValue("@id", id);

                        using (SqlDataReader dr = cmdBul.ExecuteReader())
                        {
                            if (dr.Read())
                            {
                                eskiKasaId = Convert.ToInt32(dr["KasaId"]);
                                eskiTur = dr["HareketTuru"].ToString();
                                eskiTutar = Convert.ToDecimal(dr["Tutar"]);
                            }
                        }

                        // 2. Eski işlemin bakiye etkisini geri al
                        string sorguGeriAl = ParaGirisiMi(eskiTur)
                            ? "UPDATE Kasalar SET Bakiye = Bakiye - @tutar WHERE KasaId = @kasaId"
                            : "UPDATE Kasalar SET Bakiye = Bakiye + @tutar WHERE KasaId = @kasaId";

                        SqlCommand cmdGeriAl = new SqlCommand(sorguGeriAl, conn, tr);
                        cmdGeriAl.Parameters.AddWithValue("@tutar", eskiTutar);
                        cmdGeriAl.Parameters.AddWithValue("@kasaId", eskiKasaId);
                        cmdGeriAl.ExecuteNonQuery();

                        // 3. Yeni işlemin bakiye etkisini uygula
                        string sorguYeniUygula = ParaGirisiMi(yeniTur)
                            ? "UPDATE Kasalar SET Bakiye = Bakiye + @tutar WHERE KasaId = @kasaId"
                            : "UPDATE Kasalar SET Bakiye = Bakiye - @tutar WHERE KasaId = @kasaId";

                        SqlCommand cmdYeni = new SqlCommand(sorguYeniUygula, conn, tr);
                        cmdYeni.Parameters.AddWithValue("@tutar", yeniTutar);
                        cmdYeni.Parameters.AddWithValue("@kasaId", yeniKasaId);
                        cmdYeni.ExecuteNonQuery();

                        // 4. Hareket tablosundaki satırı güncelle
                        string sorguGuncelle = @"UPDATE KasaHareketleri 
                                                 SET KasaId = @kasaId, HareketTuru = @tur, Tutar = @tutar, Aciklama = @aciklama 
                                                 WHERE HareketId = @id";
                        SqlCommand cmdGuncelle = new SqlCommand(sorguGuncelle, conn, tr);
                        cmdGuncelle.Parameters.AddWithValue("@kasaId", yeniKasaId);
                        cmdGuncelle.Parameters.AddWithValue("@tur", yeniTur);
                        cmdGuncelle.Parameters.AddWithValue("@tutar", yeniTutar);
                        cmdGuncelle.Parameters.AddWithValue("@aciklama", txtAciklama.Text.Trim());
                        cmdGuncelle.Parameters.AddWithValue("@id", id);
                        cmdGuncelle.ExecuteNonQuery();

                        tr.Commit();
                    }
                    catch
                    {
                        tr.Rollback();
                        throw;
                    }
                }

                MessageBox.Show("Kasa hareketi ve ilgili bakiye güncellendi.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Temizle();
                HareketListele();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Güncelleme hatası: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // TABLODAN SATIR SEÇİNCE KUTULARI DOLDURMA
        private void dataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                txtHareketId.Text = dataGridView1.Rows[e.RowIndex].Cells[0].Value?.ToString();
                cmbKasa.Text = dataGridView1.Rows[e.RowIndex].Cells[1].Value?.ToString();
                cmbHareketTuru.Text = dataGridView1.Rows[e.RowIndex].Cells[2].Value?.ToString();
                txtTutar.Text = dataGridView1.Rows[e.RowIndex].Cells[3].Value?.ToString();
                txtAciklama.Text = dataGridView1.Rows[e.RowIndex].Cells[4].Value?.ToString();
            }
        }

        // SOL MENÜ GEÇİŞLERİ (Kopyalamadan gelen tüm Designer metot isimleriyle uyumludur)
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

        private void btnGelirGider_Click(object sender, EventArgs e)
        {
            FrmGelirGider frm = new FrmGelirGider();
            frm.FormClosed += (s, args) => Application.Exit();
            frm.Show();
            this.Hide();
        }

        private void btnBankProcessForm_Click(object sender, EventArgs e)
        {
            FrmGelirGider frm = new FrmGelirGider();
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
            FrmDashboard frm = new FrmDashboard();
            frm.FormClosed += (s, args) => Application.Exit();
            frm.Show();
            this.Hide();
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
            FrmButceLimitleri frm = new FrmButceLimitleri();
            frm.FormClosed += (s, args) => Application.Exit();
            frm.Show();
            this.Hide();
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }
    }
}