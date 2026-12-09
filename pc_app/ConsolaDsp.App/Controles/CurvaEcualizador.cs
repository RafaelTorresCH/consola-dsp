// Curva del ecualizador de 20 Hz a 20 kHz en escala logarítmica (diseno.md §8). La
// respuesta se calcula con ConsolaDsp.Core (mismas fórmulas RBJ que la placa). Cada banda
// tiene un punto sobre la curva: arriba/abajo cambia la ganancia; en modo avanzado,
// izquierda/derecha cambia la frecuencia y la rueda cambia la Q de los picos.
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using ConsolaDsp.App.ViewModels;
using ConsolaDsp.Core;
using ConsolaDsp.Core.Ecualizador;

namespace ConsolaDsp.App.Controles;

public sealed class CurvaEcualizador : FrameworkElement
{
    private const double DbEscala = 15;                // eje de −15 a +15 dB
    private const int PuntosCurva = 240;
    private const double RadioPunto = 7.5;
    private const double RadioToque = 16;
    private static readonly Thickness Margen = new(44, 18, 28, 38);
    private static readonly double[] MarcasHz = { 20, 50, 100, 200, 500, 1000, 2000, 5000, 10000, 20000 };
    private static readonly double[] MarcasDb = { -12, -6, 0, 6, 12 };

    public static readonly DependencyProperty BandasProperty = DependencyProperty.Register(
        nameof(Bandas), typeof(IList<BandaViewModel>), typeof(CurvaEcualizador),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, AlCambiarBandas));

    public static readonly DependencyProperty ModoAvanzadoProperty = DependencyProperty.Register(
        nameof(ModoAvanzado), typeof(bool), typeof(CurvaEcualizador),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

    private static readonly double[] Frecuencias = Curva.Frecuencias(PuntosCurva);

    private BandaViewModel? _arrastrada;
    private BandaViewModel? _encima;
    private Point _inicio;
    private double _gananciaInicial;
    private double _f0Inicial;

    public CurvaEcualizador()
    {
        Focusable = false;
        ClipToBounds = true;
    }

    public IList<BandaViewModel>? Bandas { get => (IList<BandaViewModel>?)GetValue(BandasProperty); set => SetValue(BandasProperty, value); }
    public bool ModoAvanzado { get => (bool)GetValue(ModoAvanzadoProperty); set => SetValue(ModoAvanzadoProperty, value); }

    private static void AlCambiarBandas(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var curva = (CurvaEcualizador)d;
        if (e.OldValue is IList<BandaViewModel> viejas)
        {
            foreach (var b in viejas)
            {
                b.PropertyChanged -= curva.AlCambiarBanda;
            }
        }
        if (e.NewValue is IList<BandaViewModel> nuevas)
        {
            foreach (var b in nuevas)
            {
                b.PropertyChanged += curva.AlCambiarBanda;
            }
        }
    }

    private void AlCambiarBanda(object? s, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(BandaViewModel.Ajuste))
        {
            InvalidateVisual();
        }
    }

    // ---- geometría ------------------------------------------------------------------

    private Rect Area => new(Margen.Left, Margen.Top,
        Math.Max(1, ActualWidth - Margen.Left - Margen.Right), Math.Max(1, ActualHeight - Margen.Top - Margen.Bottom));

    private double X(double f)
    {
        var a = Area;
        double t = Math.Log(f / Config.CurvaFMinHz) / Math.Log((double)Config.CurvaFMaxHz / Config.CurvaFMinHz);
        return a.Left + t * a.Width;
    }

    private double FDeX(double x)
    {
        var a = Area;
        double t = (x - a.Left) / a.Width;
        return Config.CurvaFMinHz * Math.Pow((double)Config.CurvaFMaxHz / Config.CurvaFMinHz, t);
    }

    private double Y(double db)
    {
        var a = Area;
        return a.Top + (DbEscala - Math.Clamp(db, -DbEscala, DbEscala)) / (2 * DbEscala) * a.Height;
    }

    private double PixelesPorDb => Area.Height / (2 * DbEscala);

    private Point PuntoDe(BandaViewModel b, IReadOnlyList<Core.Protocolo.AjusteBanda> ajustes) =>
        new(X(b.F0Hz), Y(Curva.RespuestaDb(ajustes, b.F0Hz)));

    // ---- dibujo ---------------------------------------------------------------------

    protected override void OnRender(DrawingContext dc)
    {
        var area = Area;
        double ppd = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        var suave = Recurso("TextoSuave", Colors.Gray);
        var rejilla = new Pen(new SolidColorBrush(Color.FromArgb(0x66, 0x33, 0x41, 0x55)), 1);
        rejilla.Freeze();
        dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize));

        // Fondo del área de gráfica con gradiente sutil de estudio
        var fondoGrafica = new LinearGradientBrush(
            Color.FromRgb(0x0E, 0x15, 0x22),
            Color.FromRgb(0x13, 0x1C, 0x2C),
            90);
        dc.DrawRoundedRectangle(fondoGrafica, new Pen(Recurso("Borde", Colors.DimGray), 1), area, 8, 8);

        foreach (double marca in MarcasDb)
        {
            double y = Y(marca);
            dc.DrawLine(marca == 0
                ? new Pen(new SolidColorBrush(Color.FromArgb(0xAA, 0x64, 0x74, 0x8B)), 1.2) { DashStyle = DashStyles.Dash }
                : rejilla,
                new Point(area.Left, y), new Point(area.Right, y));
            Texto(dc, marca.ToString("+0;−0;0", CultureInfo.InvariantCulture), new Point(area.Left - 8, y), suave, ppd, alinearDerecha: true);
        }
        foreach (double f in MarcasHz)
        {
            double x = X(f);
            if (x > area.Left + 1 && x < area.Right - 1)
            {
                dc.DrawLine(rejilla, new Point(x, area.Top), new Point(x, area.Bottom));
            }
            string t = f >= 1000 ? (f / 1000).ToString(CultureInfo.InvariantCulture) + "k" : f.ToString(CultureInfo.InvariantCulture);
            Texto(dc, t, new Point(x, area.Bottom + 13), suave, ppd, centrar: true);
        }
        Texto(dc, "dB", new Point(area.Left - 8, area.Top - 9), suave, ppd, alinearDerecha: true);
        Texto(dc, "Hz", new Point(area.Right + 14, area.Bottom + 13), suave, ppd, centrar: true);

        var bandas = Bandas;
        if (bandas == null || bandas.Count == 0)
        {
            return;
        }
        var ajustes = bandas.Select(b => b.Ajuste).ToArray();
        var db = Curva.Calcular(ajustes, Frecuencias);

        // relleno entre la curva y 0 dB, y la línea
        var linea = new StreamGeometry();
        var relleno = new StreamGeometry();
        using (var l = linea.Open())
        using (var r = relleno.Open())
        {
            l.BeginFigure(new Point(X(Frecuencias[0]), Y(db[0])), false, false);
            r.BeginFigure(new Point(X(Frecuencias[0]), Y(0)), true, true);
            r.LineTo(new Point(X(Frecuencias[0]), Y(db[0])), false, false);
            for (int i = 1; i < Frecuencias.Length; i++)
            {
                var p = new Point(X(Frecuencias[i]), Y(db[i]));
                l.LineTo(p, true, true);
                r.LineTo(p, false, false);
            }
            r.LineTo(new Point(X(Frecuencias[^1]), Y(0)), false, false);
        }
        var colorAcento = (Recurso("Acento", Colors.DodgerBlue) as SolidColorBrush)?.Color ?? Colors.DodgerBlue;
        var brillo = new LinearGradientBrush(
            Color.FromArgb(0x55, colorAcento.R, colorAcento.G, colorAcento.B),
            Color.FromArgb(0x0D, colorAcento.R, colorAcento.G, colorAcento.B),
            90);
        dc.DrawGeometry(brillo, null, relleno);
        dc.DrawGeometry(null, new Pen(new SolidColorBrush(Color.FromArgb(0x50, colorAcento.R, colorAcento.G, colorAcento.B)), 6) { LineJoin = PenLineJoin.Round }, linea);
        dc.DrawGeometry(null, new Pen(new SolidColorBrush(colorAcento), 2.5) { LineJoin = PenLineJoin.Round }, linea);

        foreach (var b in bandas)
        {
            var p = PuntoDe(b, ajustes);
            bool activo = b == _arrastrada || b == _encima;
            dc.DrawEllipse(new SolidColorBrush(Color.FromArgb(activo ? (byte)0x65 : (byte)0x38, colorAcento.R, colorAcento.G, colorAcento.B)), null, p,
                RadioPunto + (activo ? 8 : 5), RadioPunto + (activo ? 8 : 5));
            dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(0x0B, 0x0F, 0x17)), new Pen(new SolidColorBrush(colorAcento), 2.8), p, RadioPunto, RadioPunto);
            dc.DrawEllipse(new SolidColorBrush(Colors.White), null, p, 2.2, 2.2);
            Texto(dc, b.GananciaTexto.Replace(" dB", ""), new Point(Math.Clamp(p.X, area.Left + 14, area.Right - 14), area.Bottom + 28),
                Recurso("Texto", Colors.White), ppd, centrar: true);
            if (ModoAvanzado)
            {
                double arriba = p.Y - 22 < area.Top + 8 ? p.Y + 22 : p.Y - 22;
                Texto(dc, b.DetalleTexto, new Point(Math.Clamp(p.X, area.Left + 52, area.Right - 52), arriba),
                    Recurso("AcentoClaro", Colors.LightSkyBlue), ppd, centrar: true);
            }
        }
    }

    private static void Texto(DrawingContext dc, string s, Point p, Brush color, double ppd,
        bool centrar = false, bool alinearDerecha = false)
    {
        var ft = new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            new Typeface("Segoe UI"), 11, color, ppd);
        double x = alinearDerecha ? p.X - ft.Width : centrar ? p.X - ft.Width / 2 : p.X;
        dc.DrawText(ft, new Point(x, p.Y - ft.Height / 2));
    }

    // ---- ratón ----------------------------------------------------------------------

    private BandaViewModel? BandaEn(Point p)
    {
        var bandas = Bandas;
        if (bandas == null)
        {
            return null;
        }
        var ajustes = bandas.Select(b => b.Ajuste).ToArray();
        BandaViewModel? mejor = null;
        double dMin = RadioToque;
        foreach (var b in bandas)
        {
            double d = (PuntoDe(b, ajustes) - p).Length;
            if (d <= dMin)
            {
                dMin = d;
                mejor = b;
            }
        }
        return mejor;
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        var p = e.GetPosition(this);
        var b = BandaEn(p);
        if (b == null)
        {
            return;
        }
        if (e.ClickCount == 2)
        {
            b.GananciaDb = 0;
            e.Handled = true;
            return;
        }
        _arrastrada = b;
        _inicio = p;
        _gananciaInicial = b.GananciaDb;
        _f0Inicial = b.F0Hz;
        CaptureMouse();
        e.Handled = true;
        InvalidateVisual();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        var p = e.GetPosition(this);
        if (_arrastrada != null && IsMouseCaptured)
        {
            _arrastrada.GananciaDb = _gananciaInicial + (_inicio.Y - p.Y) / PixelesPorDb;
            if (ModoAvanzado)
            {
                _arrastrada.F0Hz = FDeX(X(_f0Inicial) + (p.X - _inicio.X));
            }
            return;
        }
        var encima = BandaEn(p);
        if (encima != _encima)
        {
            _encima = encima;
            Cursor = encima == null ? null : ModoAvanzado ? Cursors.SizeAll : Cursors.SizeNS;
            ToolTip = encima == null ? null : encima.Nombre;
            InvalidateVisual();
        }
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        if (_arrastrada != null)
        {
            _arrastrada = null;
            ReleaseMouseCapture();
            InvalidateVisual();
        }
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        _encima = null;
        InvalidateVisual();
    }

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        var b = _arrastrada ?? BandaEn(e.GetPosition(this));
        if (!ModoAvanzado || b == null || !b.TieneQ)
        {
            return;
        }
        b.Q *= Math.Pow(1.1, e.Delta / 120.0);
        e.Handled = true;
    }

    private Brush Recurso(string clave, Color respaldo) =>
        TryFindResource(clave) as Brush ?? new SolidColorBrush(respaldo);
}
