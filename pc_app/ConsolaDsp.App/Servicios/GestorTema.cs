// Cambia en vivo la paleta entre Modo Oscuro (Black) y Modo Claro (Light) estilo Apple
// actualizando los SolidColorBrush en Application.Current.Resources (DynamicResource).
using System.Windows;
using System.Windows.Media;

namespace ConsolaDsp.App.Servicios;

public static class GestorTema
{
    public static event Action? Cambiado;

    public static bool EsOscuro { get; private set; } = true;

    public static void Aplicar(bool oscuro)
    {
        EsOscuro = oscuro;
        var res = Application.Current?.Resources;
        if (res == null)
        {
            return;
        }

        if (oscuro)
        {
            Fijar(res, "Fondo", "#0B0B0D");
            Fijar(res, "Superficie", "#111114");
            Fijar(res, "Panel", "#151519");
            Fijar(res, "Control", "#1C1C21");
            Fijar(res, "ControlHover", "#25252B");
            Fijar(res, "Seleccion", "#22222A");
            Fijar(res, "SegmentoActivo", "#2C2C34");
            Fijar(res, "Borde", "#222228");
            Fijar(res, "BordeFuerte", "#32323A");
            Fijar(res, "Texto", "#F5F5F7");
            Fijar(res, "TextoInverso", "#0B0B0D");
            Fijar(res, "TextoSuave", "#8E8E93");
            Fijar(res, "TextoTenue", "#5A5A60");
            Fijar(res, "Acento", "#0A84FF");
            Fijar(res, "AcentoClaro", "#409CFF");
            Fijar(res, "Rojo", "#FF453A");
            Fijar(res, "Verde", "#30D158");
            Fijar(res, "Ambar", "#FFD60A");
            Fijar(res, "PistaSlider", "#2C2C33");
            Fijar(res, "ScrollThumb", "#2E2E35");

            // Gráfica EQ y Perillas (oscuro mate)
            Fijar(res, "FondoGrafica", "#101013");
            Fijar(res, "RejillaGrafica", "#1B1B20");
            Fijar(res, "LineaCeroGrafica", "#32323A");
            Fijar(res, "PuntoCentroGrafica", "#0B0B0D");
            Fijar(res, "PerillaPista", "#282830");
            Fijar(res, "PerillaCentro", "#232328");
            Fijar(res, "PerillaBorde", "#16161A");
            Fijar(res, "PerillaAnillo", "#2E2E36");
            Fijar(res, "PerillaAguja", "#F5F5F7");
        }
        else
        {
            Fijar(res, "Fondo", "#F5F5F7");
            Fijar(res, "Superficie", "#FFFFFF");
            Fijar(res, "Panel", "#FFFFFF");
            Fijar(res, "Control", "#ECECF0");
            Fijar(res, "ControlHover", "#E2E2E8");
            Fijar(res, "Seleccion", "#E8E8EE");
            Fijar(res, "SegmentoActivo", "#FFFFFF");
            Fijar(res, "Borde", "#E2E2E8");
            Fijar(res, "BordeFuerte", "#D1D1D6");
            Fijar(res, "Texto", "#1D1D1F");
            Fijar(res, "TextoInverso", "#FFFFFF");
            Fijar(res, "TextoSuave", "#6E6E73");
            Fijar(res, "TextoTenue", "#8E8E93");
            Fijar(res, "Acento", "#007AFF");
            Fijar(res, "AcentoClaro", "#0066D6");
            Fijar(res, "Rojo", "#FF3B30");
            Fijar(res, "Verde", "#28CD41");
            Fijar(res, "Ambar", "#FF9500");
            Fijar(res, "PistaSlider", "#D8D8DF");
            Fijar(res, "ScrollThumb", "#C7C7CC");

            // Gráfica EQ y Perillas (claro aluminio)
            Fijar(res, "FondoGrafica", "#FFFFFF");
            Fijar(res, "RejillaGrafica", "#EFEFF4");
            Fijar(res, "LineaCeroGrafica", "#D1D1D6");
            Fijar(res, "PuntoCentroGrafica", "#FFFFFF");
            Fijar(res, "PerillaPista", "#E2E2E8");
            Fijar(res, "PerillaCentro", "#FFFFFF");
            Fijar(res, "PerillaBorde", "#E6E6EC");
            Fijar(res, "PerillaAnillo", "#D1D1D6");
            Fijar(res, "PerillaAguja", "#1D1D1F");
        }

        Cambiado?.Invoke();
    }

    private static void Fijar(ResourceDictionary res, string clave, string hex)
    {
        var color = (Color)ColorConverter.ConvertFromString(hex);
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        res[clave] = brush;
    }
}
