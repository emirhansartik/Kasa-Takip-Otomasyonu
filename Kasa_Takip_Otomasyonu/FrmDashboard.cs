using System;
using System.Data.SqlClient;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;

namespace Kasa_Takip_Otomasyonu
{
    public partial class FrmDashboard : Form
    {
        #region Veritabanı Bağlantısı ve Form Yükleme

        // Veritabanı bağlantı adresini tek merkezden yönetmek için ortak Baglanti sınıfını kullanıyoruz
        private readonly Baglanti bgl = new Baglanti();

        public FrmDashboard()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Dashboard ekranı açıldığında özet istatistik kartlarını ve grafikleri canlı verilerle doldurur.
        /// </summary>
        private void FrmDashboard_Load(object sender, EventArgs e)
        {
            KartVerileriniGetir();
            GrafikleriDoldur();
        }

        #endregion

        #region Üst İstatistik Kartları (ExecuteScalar & Aggregate Fonksiyonlar)

        /// <summary>
        /// Tüm kasaların toplam bakiyesini ve içinde bulunulan aya ait gelir-gider toplamlarını hesaplar.
        /// </summary>
        private void KartVerileriniGetir()
        {
            try
            {
                // 'using' bloğu: Sorgu tamamlandığında açık kalan SQL bağlantısını bellekten (RAM) otomatik temizler
                using (SqlConnection conn = bgl.Baglan())
                {
                    // 1. MAVİ KART: Tüm kasalardaki toplam bakiye
                    // ISNULL(..., 0): Tabloda hiç kayıt yoksa NULL dönüp programın çökmesini engeller, 0 döndürür
                    SqlCommand cmdBakiye = new SqlCommand("SELECT ISNULL(SUM(Bakiye), 0) FROM Kasalar", conn);

                    // ExecuteScalar(): Tablo değil, tek bir hücrelik sayısal sonuç döndüren sorgularda kullanılır
                    decimal toplamBakiye = Convert.ToDecimal(cmdBakiye.ExecuteScalar());
                    lblToplamBakiye.Text = toplamBakiye.ToString("N2") + " ₺";

                    // 2. YEŞİL KART: İçinde bulunulan yıl ve aydaki toplam gelir
                    string queryGelir = @"SELECT ISNULL(SUM(Tutar), 0) FROM GelirGiderler 
                                          WHERE IslemTuru = N'Gelir' 
                                          AND MONTH(Tarih) = MONTH(GETDATE()) 
                                          AND YEAR(Tarih) = YEAR(GETDATE())";
                    SqlCommand cmdGelir = new SqlCommand(queryGelir, conn);
                    decimal aylikGelir = Convert.ToDecimal(cmdGelir.ExecuteScalar());
                    lblAylikGelir.Text = aylikGelir.ToString("N2") + " ₺";

                    // 3. KIRMIZI KART: İçinde bulunulan yıl ve aydaki toplam gider
                    string queryGider = @"SELECT ISNULL(SUM(Tutar), 0) FROM GelirGiderler 
                                          WHERE IslemTuru = N'Gider' 
                                          AND MONTH(Tarih) = MONTH(GETDATE()) 
                                          AND YEAR(Tarih) = YEAR(GETDATE())";
                    SqlCommand cmdGider = new SqlCommand(queryGider, conn);
                    decimal aylikGider = Convert.ToDecimal(cmdGider.ExecuteScalar());
                    lblAylikGider.Text = aylikGider.ToString("N2") + " ₺";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Kart verileri yüklenemedi: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion

        #region Analitik Grafikler (SqlDataReader, INNER JOIN & GROUP BY)

        /// <summary>
        /// Sol sütun grafiğine kasa bakiyelerini, sağ pasta grafiğine kategori bazlı gider dağılımını çizer.
        /// </summary>
        private void GrafikleriDoldur()
        {
            try
            {
                using (SqlConnection conn = bgl.Baglan())
                {
                    // SOL GRAFİK (Sütun Grafiği): Kasalar ve güncel bakiyeleri
                    chart1.Series.Clear();
                    var seriKasa = chart1.Series.Add("Kasa Bakiyesi");
                    seriKasa.ChartType = SeriesChartType.Column;
                    seriKasa.IsValueShownAsLabel = true; // Sütunların üzerinde net bakiyeyi gösterir
                    seriKasa.LabelFormat = "N0";

                    if (chart1.ChartAreas.Count > 0)
                    {
                        chart1.ChartAreas[0].AxisX.Interval = 1; // Tüm kasa isimlerinin eksende eksiksiz görünmesini sağlar
                        chart1.ChartAreas[0].AxisX.MajorGrid.Enabled = false;
                    }

                    SqlCommand cmdKasa = new SqlCommand("SELECT KasaAd, Bakiye FROM Kasalar ORDER BY Bakiye DESC", conn);

                    // SqlDataReader: Veritabanından gelen satırları ileri yönlü ve hızlı okumak için kullanılır
                    using (SqlDataReader drKasa = cmdKasa.ExecuteReader())
                    {
                        while (drKasa.Read())
                        {
                            seriKasa.Points.AddXY(drKasa["KasaAd"].ToString(), drKasa["Bakiye"]);
                        }
                    }

                    // SAĞ GRAFİK (Pasta Grafiği): Kategorilere göre gider dağılımı
                    // INNER JOIN ile kategori adlarını alıyor, GROUP BY ile her kategoriyi kendi içinde topluyoruz
                    chart2.Series.Clear();
                    var seriKategori = chart2.Series.Add("Gider Dağılımı");
                    seriKategori.ChartType = SeriesChartType.Pie;
                    seriKategori.IsValueShownAsLabel = true; // Dilimlerin üzerinde toplam harcamayı gösterir
                    seriKategori.LabelFormat = "N0";

                    string queryKategori = @"SELECT K.KategoriAd, ISNULL(SUM(G.Tutar), 0) AS Toplam 
                                             FROM GelirGiderler G 
                                             INNER JOIN Kategoriler K ON G.KategoriId = K.KategoriId 
                                             WHERE G.IslemTuru = N'Gider' 
                                             GROUP BY K.KategoriAd";

                    SqlCommand cmdKat = new SqlCommand(queryKategori, conn);
                    using (SqlDataReader drKat = cmdKat.ExecuteReader())
                    {
                        while (drKat.Read())
                        {
                            seriKategori.Points.AddXY(drKat["KategoriAd"].ToString(), drKat["Toplam"]);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Grafik verileri yüklenemedi: " + ex.Message, "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        #endregion

        #region Sol Menü Geçişleri (DRY Prensibi ile Ortak Form Yönetimi)

        /// <summary>
        /// Kod tekrarını önlemek için tüm menü geçişlerini ve bellek kapanış kontrolünü tek metotta toplar.
        /// </summary>
        private void FormAc(Form hedefForm)
        {
            // Açılan yeni form kapatıldığında arka planda gizli kalan formların RAM'de asılı kalmasını önler
            hedefForm.FormClosed += (s, args) => Application.Exit();
            hedefForm.Show();
            this.Hide();
        }

        private void btnCategoriesForm_Click(object sender, EventArgs e)
        {
            FormAc(new FrmCategories());
        }

        private void frmBanksForm_Click(object sender, EventArgs e)
        {
            FormAc(new FrmKasalar());
        }

        private void btnBillForm_Click(object sender, EventArgs e)
        {
            FormAc(new FrmGelirGider());
        }

        private void btnBankProcessForm_Click(object sender, EventArgs e)
        {
            FormAc(new FrmKasaHareketleri());
        }

        private void btnSettings_Click(object sender, EventArgs e)
        {
            FormAc(new FrmButceLimitleri());
        }

        // Dashboard butonuna tekrar tıklandığında kartları ve grafikleri canlı olarak yeniler
        private void button5_Click(object sender, EventArgs e)
        {
            KartVerileriniGetir();
            GrafikleriDoldur();
        }

        private void btnExit_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
        }

        #endregion
    }
}