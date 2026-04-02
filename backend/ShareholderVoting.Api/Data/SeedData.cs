using ShareholderVoting.Api.Models;

namespace ShareholderVoting.Api.Data;

public static class SeedData
{
    // Snapshot nay mo phong du lieu da import tu VSD.
    public static IReadOnlyList<Shareholder> Shareholders() =>
    [
        new()
        {
            Id = "sh-001",
            Code = "CD001",
            FullName = "Nguyen Thi Minh Chau",
            TaxCode = "0301456789",
            Shares = 320000,
            VotingPercent = 32m,
            ProxyStatus = "Tu tham du",
            Status = "Da check-in"
        },
        new()
        {
            Id = "sh-002",
            Code = "CD002",
            FullName = "Tran Duc Hieu",
            TaxCode = "0301894561",
            Shares = 210000,
            VotingPercent = 21m,
            ProxyStatus = "Uy quyen hop le",
            Status = "Cho check-in"
        },
        new()
        {
            Id = "sh-003",
            Code = "CD003",
            FullName = "Le Hoang Nam",
            TaxCode = "0302456123",
            Shares = 145000,
            VotingPercent = 14.5m,
            ProxyStatus = "Tu tham du",
            Status = "Cho check-in"
        },
        new()
        {
            Id = "sh-004",
            Code = "CD004",
            FullName = "Pham Quynh Huong",
            TaxCode = "0303187645",
            Shares = 125000,
            VotingPercent = 12.5m,
            ProxyStatus = "Uy quyen hop le",
            Status = "Da check-in"
        }
    ];

    // Nghi quyet duoc map tu bo yeu cau anh gui.
    public static IReadOnlyList<Resolution> Resolutions() =>
    [
        new()
        {
            Id = "rs-annual-report",
            Code = "1.1",
            Title = "Thong qua bao cao nam",
            Category = "Bao cao",
            Description = "Thong qua bao cao HDQT, Ban dieu hanh, BCTC kiem toan va Ban kiem soat.",
            ApprovalThreshold = 51m,
            VoteType = "single",
            Options = ["Tan thanh", "Khong tan thanh", "Khong y kien"]
        },
        new()
        {
            Id = "rs-dividend",
            Code = "1.2",
            Title = "Phan phoi loi nhuan",
            Category = "Tai chinh",
            Description = "Co tuc 15% tien mat va trich quy 10% loi nhuan sau thue.",
            ApprovalThreshold = 51m,
            VoteType = "weighted",
            Options = ["Thong qua", "Khong thong qua"]
        },
        new()
        {
            Id = "rs-board",
            Code = "1.3",
            Title = "Bau thanh vien HDQT va Ban kiem soat",
            Category = "Nhan su",
            Description = "Ho tro multi-select hoac bau theo danh sach ung vien.",
            ApprovalThreshold = 65m,
            VoteType = "multiple",
            Options = ["Ung vien A", "Ung vien B", "Ung vien C"]
        },
        new()
        {
            Id = "rs-plan",
            Code = "2.1",
            Title = "Ke hoach kinh doanh nam toi",
            Category = "Chien luoc",
            Description = "Doanh thu 5.000 ty va loi nhuan 500 ty.",
            ApprovalThreshold = 51m,
            VoteType = "single",
            Options = ["Thong qua", "Khong thong qua"]
        },
        new()
        {
            Id = "rs-esop",
            Code = "3.1",
            Title = "Phat hanh co phieu",
            Category = "Co phan",
            Description = "Thong qua ESOP, phat hanh rieng le va quyen mua cho co dong hien huu.",
            ApprovalThreshold = 65m,
            VoteType = "weighted",
            Options = ["Thong qua", "Khong thong qua"]
        },
        new()
        {
            Id = "rs-charter",
            Code = "4.1",
            Title = "Sua doi dieu le cong ty",
            Category = "Phap ly",
            Description = "Dieu chinh quyen co dong va co cau quan tri theo nghi quyet dai hoi.",
            ApprovalThreshold = 65m,
            VoteType = "single",
            Options = ["Dong y", "Khong dong y"]
        }
    ];
}
