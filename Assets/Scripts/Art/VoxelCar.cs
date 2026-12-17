using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// A car modelled as a tiny voxel grid (x = width, y = length with y = 0 at the tail, z = height).
    /// From this one model we get the rear view used while racing and the top-down slices the garage
    /// stacks into a spinning 3D-looking turntable.
    /// </summary>
    public class VoxelCar
    {
        public readonly int W, L, H;
        readonly Color?[,,] v;
        public VoxelCar(int w, int l, int h) { W = w; L = l; H = h; v = new Color?[w, l, h]; }

        public void Box(int x0, int x1, int y0, int y1, int z0, int z1, Color c)
        {
            for (int x = Mathf.Max(0, x0); x <= Mathf.Min(W - 1, x1); x++)
                for (int y = Mathf.Max(0, y0); y <= Mathf.Min(L - 1, y1); y++)
                    for (int z = Mathf.Max(0, z0); z <= Mathf.Min(H - 1, z1); z++)
                        v[x, y, z] = c;
        }

        /// <summary>Mirror-symmetric box: also fills the box reflected across the centre line.</summary>
        public void Sym(int x0, int x1, int y0, int y1, int z0, int z1, Color c)
        {
            Box(x0, x1, y0, y1, z0, z1, c);
            Box(W - 1 - x1, W - 1 - x0, y0, y1, z0, z1, c);
        }

        public void Recolor(int x0, int x1, System.Func<Color, bool> match, Color c)
        {
            for (int x = x0; x <= x1; x++)
                for (int y = 0; y < L; y++)
                    for (int z = 0; z < H; z++)
                        if (v[x, y, z].HasValue && match(v[x, y, z].Value)) v[x, y, z] = c;
        }

        public Color? At(int x, int y, int z) => v[x, y, z];

        static Color Shade(Color c, float f) => new Color(Mathf.Clamp01(c.r * f), Mathf.Clamp01(c.g * f), Mathf.Clamp01(c.b * f), c.a);

        /// <summary>The view from behind, bottom-centre pivot. Canvas is size x size.</summary>
        public PixelCanvas RearView(int size)
        {
            var cv = new PixelCanvas(size) { Wrap = false };
            int ox = (size - W) / 2;
            for (int x = 0; x < W; x++)
                for (int z = 0; z < H; z++)
                    for (int y = 0; y < L; y++)
                        if (v[x, y, z].HasValue)
                        {
                            float depth = y / (float)L;
                            float shade = 0.80f + 0.20f * (z / (float)H) - 0.18f * Mathf.Min(1f, y / 6f);
                            // darker at the sides to round the body
                            float edge = Mathf.Min(x, W - 1 - x) / (W * 0.5f);
                            shade *= 0.86f + 0.14f * Mathf.Min(1f, edge * 3f);
                            cv.Plot(ox + x, z + 1, Shade(v[x, y, z].Value, shade));
                            break;
                        }
            // soft contact shadow under the car
            for (int x = 1; x < W - 1; x++) cv.Plot(ox + x, 0, new Color(0f, 0f, 0f, 0.35f));
            return cv;
        }

        /// <summary>One horizontal slice, seen from above, centred on the canvas.</summary>
        public PixelCanvas Slice(int z, int size)
        {
            var cv = new PixelCanvas(size) { Wrap = false };
            int ox = (size - W) / 2, oy = (size - L) / 2;
            for (int x = 0; x < W; x++)
                for (int y = 0; y < L; y++)
                    if (v[x, y, z].HasValue)
                    {
                        float shade = 0.70f + 0.30f * (z / (float)Mathf.Max(1, H - 1));
                        cv.Plot(ox + x, oy + y, Shade(v[x, y, z].Value, shade));
                    }
            return cv;
        }

        public bool SliceHasPixels(int z)
        {
            for (int x = 0; x < W; x++)
                for (int y = 0; y < L; y++)
                    if (v[x, y, z].HasValue) return true;
            return false;
        }
    }

    /// <summary>The three garage cars.</summary>
    public static class CarModels
    {
        static Color C(float r, float g, float b) => new Color(r / 255f, g / 255f, b / 255f);
        static readonly Color Tire = new Color(0.07f, 0.07f, 0.09f), TireHi = new Color(0.22f, 0.22f, 0.26f);
        static readonly Color Glass = new Color(0.10f, 0.14f, 0.26f), Dark = new Color(0.10f, 0.10f, 0.14f);
        static readonly Color Metal = new Color(0.62f, 0.64f, 0.70f), Tail = new Color(1f, 0.16f, 0.22f), Head = new Color(1f, 0.95f, 0.65f);

        public static VoxelCar Build(CarModel m, Color body, Color accent)
        {
            switch (m)
            {
                case CarModel.DuneBuggy: return Buggy(body, accent);
                case CarModel.Truck: return Truck(body, accent);
                default: return Racecar(body, accent);
            }
        }

        static VoxelCar Racecar(Color body, Color accent)
        {
            var c = new VoxelCar(24, 48, 12);
            c.Box(3, 20, 0, 47, 1, 2, Dark);                      // floor
            c.Sym(0, 3, 4, 15, 0, 8, Tire); c.Sym(0, 3, 33, 44, 0, 7, Tire);   // wheels
            c.Sym(0, 3, 4, 15, 8, 8, TireHi); c.Sym(0, 3, 33, 44, 7, 7, TireHi);
            c.Box(4, 19, 2, 46, 2, 5, body);                      // lower body
            c.Box(2, 21, 14, 34, 2, 5, body);                     // side pods
            c.Box(5, 18, 38, 47, 3, 4, body);                     // nose
            c.Box(8, 15, 4, 16, 6, 8, body);                      // engine cover
            c.Box(7, 16, 17, 33, 6, 8, body);                     // cockpit tub
            c.Box(8, 15, 20, 30, 9, 9, body);                     // roof
            c.Box(8, 15, 17, 18, 6, 8, Glass);                    // rear window
            c.Box(8, 15, 31, 33, 6, 8, Glass);                    // windshield
            c.Recolor(11, 12, col => col.Equals(body), accent);   // racing stripe
            c.Box(1, 22, 0, 3, 9, 10, accent);                    // rear wing
            c.Sym(0, 0, 0, 3, 6, 11, accent);                     // end plates
            c.Sym(5, 6, 1, 2, 5, 8, Dark);                        // wing supports
            c.Sym(5, 7, 1, 2, 3, 4, Tail);                        // tail lights
            c.Sym(10, 11, 0, 3, 3, 4, Metal);                     // exhausts
            c.Box(6, 17, 0, 3, 1, 2, Dark);                       // diffuser
            c.Box(1, 22, 45, 47, 1, 2, accent);                   // front wing
            c.Sym(6, 7, 46, 47, 3, 3, Head);
            return c;
        }

        static VoxelCar Buggy(Color body, Color accent)
        {
            var c = new VoxelCar(26, 38, 18);
            c.Box(6, 19, 2, 36, 3, 4, Dark);                      // chassis
            c.Sym(0, 5, 3, 16, 0, 12, Tire); c.Sym(0, 5, 24, 36, 0, 11, Tire);
            for (int y = 3; y <= 36; y += 3) { c.Sym(0, 5, y, y, 12, 12, TireHi); }   // tread
            c.Sym(0, 1, 5, 14, 3, 9, TireHi);                     // hubs
            c.Box(7, 18, 8, 34, 4, 8, body);                      // tub
            c.Box(8, 17, 26, 36, 5, 7, body);                     // hood
            c.Box(8, 17, 2, 10, 4, 9, Metal);                     // engine
            c.Sym(9, 10, 1, 3, 9, 12, Metal);                     // exhaust stacks
            c.Sym(8, 11, 14, 20, 9, 12, Dark);                    // seats
            c.Sym(7, 7, 12, 12, 8, 16, accent); c.Sym(7, 7, 26, 26, 8, 16, accent);   // cage posts
            c.Box(7, 18, 12, 12, 17, 17, accent); c.Box(7, 18, 26, 26, 17, 17, accent);// cage cross bars
            c.Sym(7, 7, 12, 26, 17, 17, accent);                  // cage side bars
            c.Box(9, 16, 27, 28, 17, 17, Head);                   // light bar
            c.Sym(8, 8, 2, 2, 6, 7, Tail);
            c.Box(6, 19, 0, 1, 3, 5, accent);                     // rear bumper
            return c;
        }

        static VoxelCar Truck(Color body, Color accent)
        {
            var c = new VoxelCar(28, 60, 24);
            c.Box(6, 21, 0, 59, 4, 6, Dark);                      // chassis
            c.Sym(0, 5, 6, 19, 0, 13, Tire); c.Sym(0, 5, 40, 53, 0, 13, Tire);
            for (int y = 6; y <= 53; y += 4) c.Sym(0, 5, y, y, 14, 14, TireHi);
            c.Sym(0, 1, 9, 16, 4, 10, TireHi); c.Sym(0, 1, 43, 50, 4, 10, TireHi);
            c.Box(5, 22, 0, 26, 6, 7, Dark);                      // bed floor
            c.Sym(5, 6, 0, 26, 6, 13, body);                      // bed walls
            c.Box(5, 22, 0, 1, 6, 13, body);                      // tailgate
            c.Box(8, 19, 0, 0, 9, 10, accent);                    // tailgate stripe
            c.Box(6, 21, 28, 48, 6, 19, body);                    // cab
            c.Box(7, 20, 30, 46, 20, 20, body);                   // roof
            c.Box(9, 18, 28, 29, 13, 18, Glass);                  // rear window
            c.Box(8, 19, 48, 59, 6, 11, body);                    // hood
            c.Box(9, 18, 36, 38, 21, 22, Head);                   // roof light bar
            c.Sym(6, 6, 29, 30, 20, 23, Metal);                   // exhaust stacks
            c.Box(4, 23, 0, 2, 4, 6, Metal);                      // rear bumper
            c.Sym(6, 8, 0, 0, 9, 12, Tail);                       // tail lights
            c.Box(11, 16, 0, 0, 6, 7, Glass);                     // plate recess
            c.Box(7, 20, 57, 59, 6, 9, accent);                   // front grille band
            return c;
        }

        // ---------------- road traffic (obstacles, not playable) ----------------

        /// <summary>A slow box truck: tall cargo box with roller door, mud flaps and hazard stripes.</summary>
        public static VoxelCar BoxTruck(Color box, Color cab)
        {
            var c = new VoxelCar(30, 70, 34);
            c.Box(5, 24, 0, 69, 4, 6, Dark);                      // chassis
            c.Sym(1, 5, 4, 15, 0, 9, Tire); c.Sym(1, 5, 18, 29, 0, 9, Tire); c.Sym(1, 5, 56, 66, 0, 9, Tire);
            c.Sym(1, 5, 4, 15, 9, 9, TireHi);
            c.Box(1, 28, 0, 46, 8, 33, box);                       // cargo box
            c.Box(2, 27, 0, 0, 9, 32, Color.Lerp(box, Color.black, 0.12f));   // roller door
            for (int z = 11; z <= 31; z += 3) c.Box(2, 27, 0, 0, z, z, Color.Lerp(box, Color.black, 0.28f));
            c.Box(13, 16, 0, 0, 9, 12, Metal);                     // door handle
            c.Box(1, 28, 0, 0, 33, 33, Color.Lerp(box, Color.white, 0.3f));   // roof rim
            for (int x = 1; x <= 28; x++) c.Box(x, x, 0, 1, 5, 7, ((x / 3) % 2 == 0) ? new Color(1f, 0.75f, 0.1f) : Dark);   // hazard bumper
            c.Sym(2, 5, 0, 0, 8, 10, Tail);                        // tail lights
            c.Sym(5, 7, 1, 2, 0, 4, Dark);                         // mud flaps
            c.Box(4, 25, 48, 69, 6, 22, cab);                      // cab
            c.Box(6, 23, 60, 66, 17, 21, Glass);
            c.Box(5, 24, 47, 47, 6, 20, Dark);
            return c;
        }

        /// <summary>A rounded family minivan with a big rear window and roof rails.</summary>
        public static VoxelCar Minivan(Color body)
        {
            var c = new VoxelCar(26, 50, 22);
            c.Box(4, 21, 0, 49, 2, 4, Dark);
            c.Sym(1, 4, 5, 13, 0, 7, Tire); c.Sym(1, 4, 36, 44, 0, 7, Tire);
            c.Sym(1, 4, 5, 13, 7, 7, TireHi);
            c.Box(2, 23, 0, 47, 4, 12, body);                      // lower body
            c.Box(3, 22, 1, 40, 13, 19, body);                     // cabin
            c.Box(4, 21, 2, 38, 20, 20, body);                     // roof
            c.Box(5, 20, 1, 1, 13, 18, Glass);                     // big rear window
            c.Sym(3, 3, 4, 36, 14, 18, Glass);                     // side windows
            c.Box(6, 19, 2, 36, 21, 21, Metal);                    // roof rails
            c.Box(2, 23, 0, 0, 4, 5, Dark);                        // rear bumper
            c.Sym(2, 4, 0, 0, 8, 12, Tail);                        // tall tail lights
            c.Box(10, 15, 0, 0, 6, 7, Color.white);                // plate
            c.Box(3, 22, 41, 49, 4, 10, body);                     // hood
            c.Box(4, 21, 41, 43, 11, 17, Glass);                   // windshield
            return c;
        }
    }
}
