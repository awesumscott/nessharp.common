using NESSharp.Core;
using System;
using static NESSharp.Core.CPU6502;

namespace NESSharp.Common;

public static class Hardware {
	public static void WaitForVBlank() {
		Loop.Do_old(_ => {
			CPU6502.BIT(NES.PPU.Status);
		}).While(() => Condition.IsPositive);
	}
	public static void LoadPalettes(Action paletteDataSection, bool waitForVBlank = true) {
		AL.Comment("Load palettes");
		if (waitForVBlank)
			WaitForVBlank();
		NES.PPU.SetAddress(NES.MemoryMap.Palette);
		Loop.Repeat_PostInc(X.Set(0), 32, _ => {
			NES.PPU.Data.Write(AL.LabelFor(paletteDataSection)[X]);
		});
	}

	public static void ClearRAM() {
		Loop.Repeat_PostInc(X.Set(0), 256, _ => {
			A.Set(0);
			STA(AL.Addr(0x0000)[X]);
			STA(AL.Addr(0x0100)[X]);
			STA(AL.Addr(0x0300)[X]);
			STA(AL.Addr(0x0400)[X]);
			STA(AL.Addr(0x0500)[X]);
			STA(AL.Addr(0x0600)[X]);
			STA(AL.Addr(0x0700)[X]);
			A.Set(0xFE);
			STA(AL.Addr(0x0200)[X]);
		});
	}

	
	public static void HideAll() {
		Loop.Repeat_PostInc(CPU6502.X.Set(0), 256, _ => {
			NES.PPU.OAM.Object[CPU6502.X].Hide();
			CPU6502.X.State.Unsafe(() => {
				CPU6502.X.Inc().Inc().Inc();
			});
		});
	}

	public static void ClearNametable0(U8 val) {
		NES.PPU.SetHorizontalWrite();
		NES.PPU.SetAddress(0x2000);
		Loop.Repeat_PostInc(CPU6502.X.Set(0), 256, _ => NES.PPU.Data.Write(val, val, val, val));
	}
	public static void ClearNametable2(U8 val) {
		NES.PPU.SetHorizontalWrite();
		NES.PPU.SetAddress(0x2800);
		Loop.Repeat_PostInc(CPU6502.X.Set(0), 256, _ => NES.PPU.Data.Write(val, val, val, val));
	}
	public static void ClearNametable3(U8 val) {
		NES.PPU.SetHorizontalWrite();
		NES.PPU.SetAddress(0x2C00);
		Loop.Repeat_PostInc(CPU6502.X.Set(0), 256, _ => NES.PPU.Data.Write(val, val, val, val));
	}

	public static RegisterA GetTVSystem(VByte nmis) {
		X.Set(0);
		Y.Set(0);
		A.Set(nmis);
		Loop.Do_old().While(() => A.Equals(nmis));
		A.Set(nmis);
		
		Loop.Do_old(_ => {
			//Each iteration takes 11 cycles.
			//NTSC NES:	29780 cycles or 2707 = $A93 iterations
			//PAL NES:	33247 cycles or 3022 = $BCE iterations
			//Dendy:	35464 cycles or 3224 = $C98 iterations
			//so we can divide by $100 (rounding down), subtract ten,
			//and end up with 0=ntsc, 1=pal, 2=dendy, 3=unknown
			X.Inc();
			If.True(() => X.Equals(0), () => Y.Inc());
		}).While(() => A.Equals(nmis));

		If.True(() => A.Set(Y).Subtract(10).GreaterThanOrEqualTo(3), () => A.Set(3));
		return A;
	}

	public static class TV {
		public static readonly U8 NTSC		= 0;
		public static readonly U8 PAL		= 1;
		public static readonly U8 Dendy		= 2;
		public static readonly U8 Unknown	= 3;
	}
}
