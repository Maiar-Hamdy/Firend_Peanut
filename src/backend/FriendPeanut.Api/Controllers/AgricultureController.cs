using FriendPeanut.Application.Authorization;
﻿using Microsoft.AspNetCore.Authorization;
using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using FriendPeanut.Application.Services;

namespace FriendPeanut.Api.Controllers
{
    [ApiController]
    [Route("api/v1/agriculture")]
    [Authorize(Policy = PermissionCatalog.AgricultureManage)]
    public class AgricultureController : ControllerBase
    {
        private readonly ISeasonService _seasonService;
        private readonly IBayftService _bayftService;
        private readonly IEquipmentService _equipmentService;
        private readonly ITransportService _transportService;
        private readonly IAgricultureService _agriService;

        public AgricultureController(
            ISeasonService seasonService,
            IBayftService bayftService,
            IEquipmentService equipmentService,
            ITransportService transportService,
            IAgricultureService agriService)
        {
            _seasonService = seasonService;
            _bayftService = bayftService;
            _equipmentService = equipmentService;
            _transportService = transportService;
            _agriService = agriService;
        }

        // AGR-02: Seasons
        [HttpPost("seasons")]
        public async Task<IActionResult> CreateSeason([FromBody] SeasonRequest request, CancellationToken ct)
        {
            var result = await _seasonService.CreateAsync(request, ct);
            return CreatedAtAction(nameof(CloseSeason), new { id = result }, new { id = result });
        }

        [HttpPost("seasons/{id}/close")]
        public async Task<IActionResult> CloseSeason(Guid id, CancellationToken ct)
        {
            await _seasonService.CloseAsync(id, ct);
            return Ok(new { id, status = "Closed" });
        }

        // AGR-03: Bayft
        [HttpPost("bayfts")]
        public async Task<IActionResult> CreateBayft([FromBody] BayftRequest request, CancellationToken ct)
        {
            var result = await _bayftService.CreateAsync(request, ct);
            return CreatedAtAction(nameof(CreateBayft), new { id = result }, new { id = result });
        }

        // AGR-06, AGR-07: Equipment
        [HttpPost("equipment")]
        public async Task<IActionResult> RegisterEquipment([FromBody] EquipmentRequest request, CancellationToken ct)
        {
            var result = await _equipmentService.RegisterAsync(request, ct);
            return CreatedAtAction(nameof(RecordEquipmentUsage), new { id = result }, new { id = result });
        }

        [HttpPost("equipment/usage")]
        public async Task<IActionResult> RecordEquipmentUsage([FromBody] EquipmentUsageRequest request, CancellationToken ct)
        {
            var result = await _equipmentService.RecordUsageAsync(request, ct);
            return CreatedAtAction(nameof(RecordEquipmentUsage), new { id = result }, new { id = result });
        }

        // AGR-09: Transport
        [HttpPost("vehicles")]
        public async Task<IActionResult> RegisterVehicle([FromBody] VehicleRequest request, CancellationToken ct)
        {
            var result = await _transportService.RegisterVehicleAsync(request, ct);
            return CreatedAtAction(nameof(RecordTrip), new { id = result }, new { id = result });
        }

        [HttpPost("trips")]
        public async Task<IActionResult> RecordTrip([FromBody] TripRequest request, CancellationToken ct)
        {
            var result = await _transportService.RecordTripAsync(request, ct);
            return CreatedAtAction(nameof(RecordTrip), new { id = result }, new { id = result });
        }

        // AGR-10: Harvest Receiving
        [HttpPost("harvest")]
        [Authorize(Policy = "agriculture.harvest.receive")]
        public async Task<IActionResult> RecordHarvest([FromBody] HarvestRequest request, CancellationToken ct)
        {
            var result = await _agriService.RecordHarvestAsync(request, ct);
            return CreatedAtAction(nameof(RecordHarvest), new { id = result }, new { id = result });
        }

        // AGR-05: Stage Inputs
        [HttpPost("stages/inputs")]
        public async Task<IActionResult> IssueStageInput([FromBody] FriendPeanut.Application.Services.StageInputRequest request, CancellationToken ct)
        {
            var result = await _agriService.IssueStageInputAsync(request, ct);
            return CreatedAtAction(nameof(IssueStageInput), new { id = result }, new { id = result });
        }

        // AGR-11: Recorded Agricultural Costs
        [HttpPost("costs")]
        public async Task<IActionResult> RecordAgriculturalCost([FromBody] AgriculturalCostRequest request, CancellationToken ct)
        {
            var result = await _agriService.RecordAgriculturalCostAsync(request, ct);
            return CreatedAtAction(nameof(RecordAgriculturalCost), new { id = result }, new { id = result });
        }
    }
}

