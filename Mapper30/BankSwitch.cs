using NESSharp.Core;
using System;
using System.Collections.Generic;
using System.Linq;

namespace NESSharp.Common.Mapper30 {
	public class BankedSubroutine {
		public object Key;
		public U8 Bank;
		public Action Method;
		public BankedSubroutine(object key, U8 bank, Action method) {
			Key = key;
			Bank = bank;
			Method = method;
		}
	}
	public class BankSwitchTable : Module {
		public Label BankLabel;
		public Label SubLoLabel;
		public Label SubHiLabel;
		private List<BankedSubroutine> _list = new List<BankedSubroutine>();

		[Dependencies]
		public void Variables() {
			BankLabel  = AL.Labels["BankCallTable_Bank"];
			SubLoLabel = AL.Labels["BankCallTable_SubLo"];
			SubHiLabel = AL.Labels["BankCallTable_SubHi"];
		}
		public void Add(BankedSubroutine bs) {
			_list.Add(bs);
		}
		public void Write() {
			BankLabel.Write();
			AL.Raw(_list.Select(x => x.Bank).ToArray());
			SubLoLabel.Write();
			AL.Raw(_list.Select(x => AL.LabelFor(x.Method).Offset(-1).Lo()).ToArray());
			SubHiLabel.Write();
			AL.Raw(_list.Select(x => AL.LabelFor(x.Method).Offset(-1).Hi()).ToArray());
		}
		public U8 IndexOf(object name) => (U8)_list.IndexOf(_list.Where(x => x.Key.ToString() == name.ToString()).First());
		[Subroutine]
		private void _BankCall() {
			var bs = AL.Module<BankSwitching>();
			CPU.A.Set(BankLabel[CPU.X]);
			bs.SwitchPrgTo(CPU.A);
			CPU.A.Set(SubHiLabel[CPU.X]);
			Stack.Backup(CPU.A);
			CPU.A.Set(SubLoLabel[CPU.X]);
			Stack.Backup(CPU.A);
		}
		public void Call(Label lbl) {
			CPU.X.Set(lbl);
			AL.GoSub(_BankCall);
		}
		public void Call(LabelIndexed oli) {
			CPU.X.Set(CPU.A.Set(oli));
			AL.GoSub(_BankCall);
		}
		public void Call(object name) {
			CPU.X.Set(IndexOf(name));
			AL.GoSub(_BankCall);
		}
		public void BSCAR(object name) {
			CPU.X.Set(IndexOf(name));
			AL.GoSub(_BankSwitchCallAndRestore);
		}

		[Subroutine]
		private void _BankSwitchCallAndRestore() {
			var bs = AL.Module<BankSwitching>();
			CPU.A.Set(bs.Bank);
			Stack.Preserve(CPU.A, () => {
				AL.GoSub(_BankCall);
			});
			bs.SwitchPrgTo(CPU.A);
		}
	}
	public class BankSwitching : Module {
		public VByte Bank;

		[Dependencies]
		public void Variables() {
			Bank = VByte.New(Zp, "bank_current");
		}

		[Subroutine]
		[RegParam(Register.A, "Bank to switch to")]
		public void _SwitchBanks() {
			CPU.Y.Set(CPU.A);
			Bank.Set(CPU.Y);
			AL.Labels["BankSwitchNoSave"].Write();
			AL.LabelFor(_BankTable)[CPU.Y].Set(AL.LabelFor(_BankTable)[CPU.Y]);
		}

		[DataSection]
		private void _BankTable() {
			var bankIds = new U8[128];
			for (byte i = 0; i < 128; i++)
				bankIds[i] = i;
			AL.Raw(bankIds);
		}

		public void SwitchPrgTo(U8 bankNum) {
			if (bankNum > 31) throw new Exception("PRG bank range is 0-31");
			Bank.And(0b11100000).Or(bankNum);
			AL.GoSub(_SwitchBanks);
		}
		public void SwitchPrgTo(RegisterA a) {
			AL.Temp[0].Set(CPU.A);
			Bank.And(0b11100000).Or(AL.Temp[0]);
			AL.GoSub(_SwitchBanks);
		}
		public void SwitchChrTo(U8 bankNum) {
			if (bankNum > 31) throw new Exception("PRG bank range is 0-31");
			Carry.Clear();
			CPU.A.Set(bankNum).ROL().ROL().ROL().ROL().ROL();
			AL.Temp[0].Set(CPU.A);
			Bank.And(0b00011111).ADC(AL.Temp[0]);
			AL.GoSub(_SwitchBanks);
		}
		public void SwitchChrTo(RegisterA a) {
			Carry.Clear();
			CPU.A.ROL().ROL().ROL().ROL().ROL();
			AL.Temp[0].Set(CPU.A);
			Bank.And(0b00011111).ADC(AL.Temp[0]);
			AL.GoSub(_SwitchBanks);
		}
		public void SwitchTo(U8 bankNum) {
			if (bankNum > 31) throw new Exception("PRG bank range is 0-31");
			CPU.A.Set(bankNum);
			AL.GoSub(_SwitchBanks);
		}
		public void SwitchTo(RegisterA a) {
			AL.GoSub(_SwitchBanks);
		}
	}
}
