using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AssetManager.Application;
using AssetManager.Application.Dtos;
using AssetManager.Domain;
using Moq;
using Xunit;

namespace AssetManager.Tests
{
    public class AssetServiceTests
    {
        [Theory]
        [InlineData(1, 10, 1, 10)]
        [InlineData(2, 15, 2, 15)]
        [InlineData(1, 12, 1, 10)]
        [InlineData(0, 50, 1, 10)]
        public async Task GetPage_Keeps10Or15(int page, int requestedSize, int expectedPage, int expectedSize)
        {
            Mock<IAssetRepository> repository = new Mock<IAssetRepository>();
            repository
                .Setup(item => item.GetPageAsync(It.IsAny<AssetListCriteria>()))
                .ReturnsAsync(new AssetPage { Items = new List<Asset>(), TotalCount = 0 });

            AssetService service = new AssetService(repository.Object, "demo.user");
            PagedAssetsResponse result = await service.GetPageAsync(page, requestedSize, null, null, null, null);

            Assert.Equal(expectedPage, result.Page);
            Assert.Equal(expectedSize, result.PageSize);
        }

        [Theory]
        [InlineData("Active", true)]
        [InlineData("Maintenance", true)]
        [InlineData("InActive", true)]
        [InlineData("Inactive", false)]
        [InlineData("Closed", false)]
        [InlineData("", false)]
        public async Task Create_AcceptsOnlyListedStatuses(string status, bool allowed)
        {
            Mock<IAssetRepository> repository = RepositoryThatSaves();
            AssetService service = new AssetService(repository.Object, "demo.user");
            AssetWriteRequest request = ValidRequest();
            request.Status = status;

            AssetSaveResult result = await service.CreateAsync(request);

            if (allowed)
            {
                Assert.Equal(status, result.Asset.Status);
                return;
            }

            Assert.True(result.Errors.ContainsKey("status"));
            repository.Verify(
                item => item.CreateAsync(It.IsAny<Asset>(), It.IsAny<string>(), It.IsAny<string>()),
                Times.Never);
        }

        [Theory]
        [InlineData("AST-1001", true)]
        [InlineData("AST-0007", true)]
        [InlineData("AST-999", true)]
        [InlineData("BAD", false)]
        [InlineData("ast-1001", false)]
        public async Task Create_RequiresAstAndFourDigits(string assetCode, bool allowed)
        {
            Mock<IAssetRepository> repository = RepositoryThatSaves();
            AssetService service = new AssetService(repository.Object, "demo.user");
            AssetWriteRequest request = ValidRequest();
            request.AssetCode = assetCode;

            AssetSaveResult result = await service.CreateAsync(request);

            if (allowed)
            {
                Assert.Equal(assetCode, result.Asset.AssetCode);
                return;
            }

            Assert.True(result.Errors.ContainsKey("assetCode"));
            repository.Verify(
                item => item.CreateAsync(It.IsAny<Asset>(), It.IsAny<string>(), It.IsAny<string>()),
                Times.Never);
        }

        [Fact]
        public async Task Create_SavesASnapshot_AndReturnsTheAsset()
        {
            Mock<IAssetRepository> repository = new Mock<IAssetRepository>();
            repository
                .Setup(item => item.CreateAsync(It.IsAny<Asset>(), "demo.user", It.IsAny<string>()))
                .ReturnsAsync((Asset asset, string changedBy, string changesJson) =>
                {
                    asset.Id = 33;
                    return new AssetSaveOutcome { Asset = asset };
                });

            AssetService service = new AssetService(repository.Object, "demo.user");
            AssetSaveResult result = await service.CreateAsync(ValidRequest());

            Assert.Equal(33, result.Asset.Id);
            Assert.Equal("AST-1099", result.Asset.AssetCode);
            repository.Verify(item => item.CreateAsync(
                It.Is<Asset>(asset => asset.AssetCode == "AST-1099"),
                "demo.user",
                It.Is<string>(json => json.Contains("\"assetCode\":\"AST-1099\"") && json.Contains("\"status\":\"Active\""))));
        }

        [Fact]
        public async Task Create_ReturnsConflict_WhenTheCodeAlreadyExists()
        {
            Mock<IAssetRepository> repository = new Mock<IAssetRepository>();
            repository
                .Setup(item => item.CreateAsync(It.IsAny<Asset>(), It.IsAny<string>(), It.IsAny<string>()))
                .ReturnsAsync(new AssetSaveOutcome { DuplicateCode = true });

            AssetService service = new AssetService(repository.Object, "demo.user");
            AssetSaveResult result = await service.CreateAsync(ValidRequest());

            Assert.True(result.Conflict);
            Assert.Null(result.Asset);
        }

        [Fact]
        public async Task Update_DoesNotWrite_WhenNothingChanged()
        {
            Asset current = SampleAsset();
            Mock<IAssetRepository> repository = new Mock<IAssetRepository>();
            repository.Setup(item => item.GetByIdAsync(1)).ReturnsAsync(current);

            AssetService service = new AssetService(repository.Object, "demo.user");
            AssetSaveResult result = await service.UpdateAsync(1, RequestFrom(current));

            Assert.Equal("AST-1001", result.Asset.AssetCode);
            repository.Verify(
                item => item.UpdateAsync(It.IsAny<Asset>(), It.IsAny<string>(), It.IsAny<string>()),
                Times.Never);
        }

        [Fact]
        public async Task Update_StoresOnlyTheChangedStatus()
        {
            Asset current = SampleAsset();
            Mock<IAssetRepository> repository = new Mock<IAssetRepository>();
            repository.Setup(item => item.GetByIdAsync(1)).ReturnsAsync(current);
            repository
                .Setup(item => item.UpdateAsync(It.IsAny<Asset>(), "demo.user", It.IsAny<string>()))
                .ReturnsAsync((Asset asset, string changedBy, string changesJson) => new AssetSaveOutcome { Asset = asset });

            AssetWriteRequest request = RequestFrom(current);
            request.Status = "Maintenance";

            AssetService service = new AssetService(repository.Object, "demo.user");
            AssetSaveResult result = await service.UpdateAsync(1, request);

            Assert.Equal("Maintenance", result.Asset.Status);
            repository.Verify(item => item.UpdateAsync(
                It.Is<Asset>(asset => asset.Status == "Maintenance"),
                "demo.user",
                It.Is<string>(json =>
                    json.Contains("\"field\":\"status\"") &&
                    json.Contains("\"oldValue\":\"Active\"") &&
                    json.Contains("\"newValue\":\"Maintenance\""))));
        }

        private static Mock<IAssetRepository> RepositoryThatSaves()
        {
            Mock<IAssetRepository> repository = new Mock<IAssetRepository>();
            repository
                .Setup(item => item.CreateAsync(It.IsAny<Asset>(), "demo.user", It.IsAny<string>()))
                .ReturnsAsync((Asset asset, string changedBy, string changesJson) =>
                {
                    asset.Id = 33;
                    return new AssetSaveOutcome { Asset = asset };
                });

            return repository;
        }

        private static AssetWriteRequest ValidRequest()
        {
            return new AssetWriteRequest
            {
                AssetCode = "AST-1099",
                Name = "Lobby Display",
                Category = "Display",
                Location = "Toronto",
                Status = "Active"
            };
        }

        private static Asset SampleAsset()
        {
            return new Asset
            {
                Id = 1,
                AssetCode = "AST-1001",
                Name = "Lobby Display",
                Category = "Display",
                Location = "Toronto",
                Status = "Active",
                CreatedAt = new DateTime(2026, 12, 1, 15, 0, 0, DateTimeKind.Utc),
                UpdatedAt = new DateTime(2026, 12, 1, 15, 0, 0, DateTimeKind.Utc)
            };
        }

        private static AssetWriteRequest RequestFrom(Asset asset)
        {
            return new AssetWriteRequest
            {
                AssetCode = asset.AssetCode,
                Name = asset.Name,
                Category = asset.Category,
                Location = asset.Location,
                Status = asset.Status
            };
        }
    }
}
