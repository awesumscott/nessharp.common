using System;
using System.Collections.Generic;
using System.Text;
using NESSharp.Core;


namespace NESSharp.Common {
	public class ChrCopy : Module {

	}
}

namespace NESSharp.Common.Mapper30 {
	public class CopyChr_old : Module {
		public Ptr GraphicsPtr;
		public Address Bank;

		[Dependencies]
		public void Variables() {
			GraphicsPtr = Ptr.New(Zp, "GraphicsPtr");
		}
		[RegParam(Register.A, "Bank to switch to")]
		[RegParam(Register.X, "16 byte blocks to copy")]
		[RegParam(Register.Y, "Starting offset")]
		[Subroutine]
		public void ChrCopy() {
			AL.Comment("Copy a chunk to CHR (<=255 bytes)");

			NES.PPU.Address.Write(CPU.Y, (U8)0); //Hi then Lo
			CPU.Y.Set(0); //starting index into the first page

			Loop.Do_old(_ => {
				Loop.Do_old(_ => {
					NES.PPU.Data.Write(GraphicsPtr[CPU.Y]);
					CPU.Y.Inc();
				}).While(() => CPU.Y.NotEquals(0));
				GraphicsPtr.Hi.Inc();
				CPU.X.Dec();
			}).While(() => CPU.X.NotEquals(0));
		}
		[Subroutine]
		public void ChrPageCopy00() {
			var bs = AL.Module<BankSwitching>();
			const byte CHR_ONE_PAGE = 16;

			CPU.X.Set(bs.Bank);
			bs.SwitchTo(CPU.A);
			CPU.A.State.Push();
			Stack.Backup(Register.X);

			CPU.X.Set(CHR_ONE_PAGE);
			CPU.Y.Set(0);
			AL.GoSub(ChrCopy);

			Stack.Restore(Register.A);

			CPU.X.State.Pop();
			CPU.X.State.Alter();

			bs.SwitchTo(CPU.A);
		}
		[Subroutine]
		public void ChrPageCopy10() {
			var bs = AL.Module<BankSwitching>();
			const byte CHR_ONE_PAGE = 16;

			CPU.X.Set(bs.Bank);
			bs.SwitchTo(CPU.A);
			CPU.A.State.Push();
			Stack.Backup(Register.X);

			CPU.X.Set(CHR_ONE_PAGE);
			CPU.Y.Set(0x10);
			AL.GoSub(ChrCopy);

			Stack.Restore(Register.A);

			CPU.X.State.Pop();
			CPU.X.State.Alter();

			bs.SwitchTo(CPU.A);
		}
		[Subroutine]
		public void FullChrCopy() {
			var bs = AL.Module<BankSwitching>();
			const byte CHR_TWO_PAGES = 32;
			AL.Comment("Backup current bank");
			CPU.A.Set(bs.Bank);
			Stack.Backup(Register.A);

			bs.SwitchPrgTo(30);

			CPU.X.Set(CHR_TWO_PAGES);
			CPU.Y.Set(0);
			AL.GoSub(ChrCopy);

			Stack.Restore(Register.A);
			AL.GoSub(bs._SwitchBanks);
		}
	}
}
