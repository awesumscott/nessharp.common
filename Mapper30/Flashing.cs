using NESSharp.Core;

namespace NESSharp.Common.Mapper30;

public class Flashing : Module {
	//These variables need to be located in the Zero Page, due to the need for Indirect addressing.
	private VByte TargetBank;
	private Ptr TargetAddress;
	private VByte SourceAddress;
	private VByte ReturnBank;
	private Address FlashRamPage      = 0x0700;
	private Address AddrWriteVerify   = 0x0;
	private Address AddrEraseSector   = 0x0;
	private Address AddrWriteByte     = 0x0;
	private Address AddrSoftwareIdentify = 0x0;

	private readonly Bus writeAddr0 = new Bus(0xC000);
	private readonly Bus writeAddr1 = new Bus(0x9555);
	private readonly Bus writeAddr2 = new Bus(0xAAAA);
	private U8 _lenTotalRamLength;

	[Dependencies]
	public void Variables() {
		TargetBank    = VByte.New(Zp, "Flashing_TargetBank");
		TargetAddress = Ptr.New(Zp,   "Flashing_TargetAddress");
		SourceAddress = VByte.New(Zp, "Flashing_SourceAddress");
		ReturnBank    = VByte.New(Zp, "Flashing_ReturnBank");

		var lenWriteVerify      = AL.Length(_WriteVerify);
		var lenEraseSector      = AL.Length(_EraseSector);
		var lenWriteByte        = AL.Length(_WriteByte);
		var lenSoftwareIdentify = AL.Length(_SoftwareIdentify);
		var ramWriteVerify      = Ram.Dim(lenWriteVerify);
		var ramEraseSector      = Ram.Dim(lenEraseSector);
		var ramWriteByte        = Ram.Dim(lenWriteByte);
		var ramSoftwareIdentify = Ram.Dim(lenSoftwareIdentify);
		AddrWriteVerify      = ramWriteVerify[0];
		AddrEraseSector      = ramEraseSector[0];
		AddrWriteByte        = ramWriteByte[0];
		AddrSoftwareIdentify = ramSoftwareIdentify[0];
		_lenTotalRamLength   = lenWriteVerify + lenEraseSector + lenWriteByte + lenSoftwareIdentify;
	}

	[CodeSection]
	private void _WriteVerify() {
		Loop.Do_old(_ => {
			CPU.A.Set(TargetAddress[CPU.Y]).CMP(TargetAddress[CPU.Y]);
		}).While(() => CPU.A.NotEquals(0));
		AL.Return();
	}
	[CodeSection]
	private void _EraseSector() {
		writeAddr0.Write(0x01);
		writeAddr1.Write(0xAA);
		writeAddr0.Write(0x00);
		writeAddr2.Write(0x55);

		writeAddr0.Write(0x01);
		writeAddr1.Write(0x80);

		writeAddr0.Write(0x01);
		writeAddr1.Write(0xAA);
		writeAddr0.Write(0x00);
		writeAddr2.Write(0x55);

		writeAddr0.Write(TargetBank);

		CPU.Y.Set(0);
		CPU.A.Set(0x30).STA(TargetAddress[CPU.Y]);
		AL.GoSub(AddrWriteVerify);
		writeAddr0.Set(ReturnBank);
		AL.Return();
	}
	[CodeSection]
	private void _WriteByte() {
		Stack.Preserve(CPU.A, () => {
			writeAddr0.Write(0x01);
			writeAddr1.Write(0xAA);
			writeAddr0.Write(0x00);
			writeAddr2.Write(0x55);

			writeAddr0.Write(0x01);
			writeAddr1.Write(0xA0);

			writeAddr0.Write(TargetBank);
		});

		CPU.A.STA(TargetAddress[CPU.Y]);
		AL.GoSub(AddrWriteVerify);
		writeAddr0.Set(ReturnBank);
		AL.Return();
	}
	[CodeSection]
	private void _SoftwareIdentify() {
		TargetAddress.Hi.Set(0x80);
		CPU.A.Set(1);
		TargetAddress.Lo.Set(CPU.A);
		writeAddr0.Write(CPU.A);
		writeAddr1.Write(0xAA);
		writeAddr0.Write(0x00);
		writeAddr2.Write(0x55);

		writeAddr0.Write(0x01);
		writeAddr1.Write(0x90);

		AL.GoSub(AddrWriteVerify);
		CPU.X.Set(AL.Addr(0x8000));
		CPU.Y.Set(AL.Addr(0x8001));
		CPU.A.Set(0xF0).STA(AL.Addr(0x8000));
		AL.GoSub(AddrWriteVerify);
		writeAddr0.Set(ReturnBank);
		AL.Return();
	}

	public void Init() {
		CPU.Y.Set(0);
		Loop.Do_old(_ => {
			AddrWriteVerify[CPU.Y].Set(CPU.A.Set(AL.LabelFor(_WriteVerify)[CPU.Y]));
			CPU.Y.Inc();
			CPU6502.CPY(_lenTotalRamLength);
		}).While(() => CPU.Y.NotEquals(0));
	}

	public void WriteByte(U8 bank, Address addr, IOperand value) {
		TargetAddress.Lo.Set(0);
		TargetAddress.Hi.Set(addr.Hi);
		TargetBank.Set(bank);
		ReturnBank.Set(bank);
		CPU.A.Set(value);
		CPU.Y.Set(addr.Lo);
		AL.GoSub(AddrWriteByte);
	}
	public void WriteByte(U8 bank, Label addr, IOperand value) {
		TargetAddress.Lo.Set(0);
		TargetAddress.Hi.Set(addr.Hi());
		TargetBank.Set(bank);
		ReturnBank.Set(bank);
		CPU.A.Set(value);
		CPU.Y.Set(addr.Lo());
		AL.GoSub(AddrWriteByte);
	}
}
